using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Online session (lobby) flow on top of SupabaseBackend. Create, join, ready, start, and leave
/// go through the online-session RPCs in supabase/migrations; player and session state is read
/// through RLS-protected queries and refreshed on an interval. Sign in with SupabaseBackend first.
/// </summary>
public class SupabaseSessionService : MonoBehaviour
{
    [SerializeField] private SupabaseBackend backend;
    [SerializeField, Min(0.5f)] private float pollIntervalSeconds = 1.5f;

    [Serializable]
    public class SessionRecord
    {
        public string id;
        public string join_code;
        public string host_id;
        public string name;
        public int max_players;
        public string status;
        public string created_at;
    }

    [Serializable]
    public class PlayerRecord
    {
        public string session_id;
        public string user_id;
        public string display_name;
        public bool is_ready;
        public string joined_at;
    }

    [Serializable] private class SessionList { public SessionRecord[] items; }
    [Serializable] private class PlayerList { public PlayerRecord[] items; }
    [Serializable] private class PostgrestError { public string message; }

    [Serializable]
    private class CreateSessionArgs
    {
        public string p_name;
        public int p_max_players;
        public string p_display_name;
    }

    [Serializable]
    private class JoinSessionArgs
    {
        public string p_code;
        public string p_display_name;
    }

    [Serializable]
    private class SessionIdArgs
    {
        public string p_session_id;
    }

    [Serializable]
    private class SetReadyArgs
    {
        public string p_session_id;
        public bool p_ready;
    }

    private readonly List<PlayerRecord> players = new List<PlayerRecord>();
    private Coroutine pollRoutine;
    private bool fetchInFlight;
    private string lastSessionBody;
    private string lastPlayersBody;

    /// <summary>The session this client has created or joined, or null.</summary>
    public SessionRecord CurrentSession { get; private set; }

    public IReadOnlyList<PlayerRecord> Players => players;

    /// <summary>True when the signed-in user hosts <see cref="CurrentSession"/>.</summary>
    public bool IsHost => CurrentSession != null && backend != null && CurrentSession.host_id == backend.UserId;

    /// <summary>Raised when the session or its player list changes. The session is null after leaving or losing it.</summary>
    public event Action<SessionRecord, IReadOnlyList<PlayerRecord>> StateChanged;

    public event Action<string> Error;

    public void CreateSession(string sessionName, int maxPlayers, string displayName, Action<bool, SessionRecord, string> callback)
    {
        if (!CanUseBackend(out string error))
        {
            callback?.Invoke(false, null, error);
            return;
        }
        if (string.IsNullOrWhiteSpace(sessionName))
        {
            callback?.Invoke(false, null, "A session name is required.");
            return;
        }

        CreateSessionArgs args = new CreateSessionArgs
        {
            p_name = sessionName.Trim(),
            p_max_players = Mathf.Clamp(maxPlayers, 2, 16),
            p_display_name = displayName ?? string.Empty
        };
        backend.CallRpc("create_session", JsonUtility.ToJson(args),
            (ok, response) => HandleSessionResponse(ok, response, callback));
    }

    /// <summary>Joins a waiting session by its join code. Joining a session you already belong to succeeds.</summary>
    public void JoinSession(string joinCode, string displayName, Action<bool, SessionRecord, string> callback)
    {
        if (!CanUseBackend(out string error))
        {
            callback?.Invoke(false, null, error);
            return;
        }
        if (string.IsNullOrWhiteSpace(joinCode))
        {
            callback?.Invoke(false, null, "A join code is required.");
            return;
        }

        JoinSessionArgs args = new JoinSessionArgs
        {
            p_code = joinCode.Trim().ToUpperInvariant(),
            p_display_name = displayName ?? string.Empty
        };
        backend.CallRpc("join_session", JsonUtility.ToJson(args),
            (ok, response) => HandleSessionResponse(ok, response, callback));
    }

    public void SetReady(bool ready, Action<bool, string> callback)
    {
        if (CurrentSession == null)
        {
            callback?.Invoke(false, "Join a session first.");
            return;
        }
        CallSessionRpc("set_ready",
            JsonUtility.ToJson(new SetReadyArgs { p_session_id = CurrentSession.id, p_ready = ready }), callback);
    }

    /// <summary>Host only. Moves the session from waiting to in_progress.</summary>
    public void StartSession(Action<bool, string> callback)
    {
        if (!IsHost)
        {
            callback?.Invoke(false, "Only the host can start the session.");
            return;
        }
        CallSessionRpc("start_session",
            JsonUtility.ToJson(new SessionIdArgs { p_session_id = CurrentSession.id }), callback);
    }

    /// <summary>Leaves the current session. If the host leaves, the session is closed for everyone.</summary>
    public void LeaveSession(Action<bool, string> callback)
    {
        if (CurrentSession == null)
        {
            callback?.Invoke(true, null);
            return;
        }
        if (!CanUseBackend(out string error))
        {
            callback?.Invoke(false, error);
            return;
        }

        string sessionId = CurrentSession.id;
        backend.CallRpc("leave_session", JsonUtility.ToJson(new SessionIdArgs { p_session_id = sessionId }),
            (ok, response) =>
            {
                if (ok && CurrentSession != null && CurrentSession.id == sessionId)
                {
                    StopTracking();
                    StateChanged?.Invoke(null, Players);
                }
                callback?.Invoke(ok, ok ? null : Describe(response));
            });
    }

    private void HandleSessionResponse(bool ok, string response, Action<bool, SessionRecord, string> callback)
    {
        if (!ok)
        {
            callback?.Invoke(false, null, Describe(response));
            return;
        }

        SessionRecord session = JsonUtility.FromJson<SessionRecord>(response);
        if (session == null || string.IsNullOrEmpty(session.id))
        {
            callback?.Invoke(false, null, "Supabase returned no session record.");
            return;
        }

        BeginTracking(session);
        callback?.Invoke(true, session, null);
    }

    private void CallSessionRpc(string functionName, string jsonBody, Action<bool, string> callback)
    {
        if (!CanUseBackend(out string error))
        {
            callback?.Invoke(false, error);
            return;
        }

        backend.CallRpc(functionName, jsonBody, (ok, response) =>
        {
            if (ok) FetchState();
            callback?.Invoke(ok, ok ? null : Describe(response));
        });
    }

    private void BeginTracking(SessionRecord session)
    {
        if (pollRoutine != null) StopCoroutine(pollRoutine);
        CurrentSession = session;
        players.Clear();
        lastSessionBody = null;
        lastPlayersBody = null;
        fetchInFlight = false;
        pollRoutine = StartCoroutine(PollLoop());
        FetchState();
    }

    private void StopTracking()
    {
        if (pollRoutine != null)
        {
            StopCoroutine(pollRoutine);
            pollRoutine = null;
        }
        CurrentSession = null;
        players.Clear();
        lastSessionBody = null;
        lastPlayersBody = null;
        fetchInFlight = false;
    }

    private IEnumerator PollLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(pollIntervalSeconds);
        while (true)
        {
            yield return wait;
            FetchState();
        }
    }

    private void FetchState()
    {
        if (fetchInFlight || CurrentSession == null || backend == null) return;

        fetchInFlight = true;
        string sessionId = CurrentSession.id;
        backend.Query("/rest/v1/game_sessions?select=*&id=eq." + sessionId, (ok, sessionBody) =>
        {
            if (!ok)
            {
                FinishFetch(sessionId, Describe(sessionBody));
                return;
            }

            string sessionJson = WrapItems(sessionBody);
            SessionList sessionList = JsonUtility.FromJson<SessionList>(sessionJson);
            if (sessionList.items == null || sessionList.items.Length == 0)
            {
                // RLS hides the session once this user is no longer a member.
                fetchInFlight = false;
                if (CurrentSession != null && CurrentSession.id == sessionId)
                {
                    StopTracking();
                    StateChanged?.Invoke(null, Players);
                    Error?.Invoke("The session is no longer available.");
                }
                return;
            }

            SessionRecord session = sessionList.items[0];
            backend.Query("/rest/v1/session_players?select=*&session_id=eq." + sessionId + "&order=joined_at.asc",
                (playersOk, playersBody) =>
                {
                    if (!playersOk)
                    {
                        FinishFetch(sessionId, Describe(playersBody));
                        return;
                    }

                    fetchInFlight = false;
                    if (CurrentSession == null || CurrentSession.id != sessionId) return;
                    if (sessionBody == lastSessionBody && playersBody == lastPlayersBody) return;

                    lastSessionBody = sessionBody;
                    lastPlayersBody = playersBody;
                    PlayerList playerList = JsonUtility.FromJson<PlayerList>(WrapItems(playersBody));
                    CurrentSession = session;
                    players.Clear();
                    if (playerList.items != null) players.AddRange(playerList.items);
                    StateChanged?.Invoke(CurrentSession, Players);
                });
        });
    }

    private void FinishFetch(string sessionId, string error)
    {
        fetchInFlight = false;
        if (CurrentSession != null && CurrentSession.id == sessionId)
            Error?.Invoke(error);
    }

    private bool CanUseBackend(out string error)
    {
        if (backend == null)
        {
            error = "SupabaseBackend is not assigned.";
            return false;
        }
        if (!backend.IsSignedIn)
        {
            error = "Sign in before using online sessions.";
            return false;
        }
        error = null;
        return true;
    }

    private static string WrapItems(string body)
    {
        return "{\"items\":" + (string.IsNullOrWhiteSpace(body) ? "[]" : body) + "}";
    }

    /// <summary>Returns the PostgREST error message (for example "session_full") when present, otherwise the raw response.</summary>
    private static string Describe(string response)
    {
        if (string.IsNullOrEmpty(response)) return "Unknown error.";
        try
        {
            PostgrestError error = JsonUtility.FromJson<PostgrestError>(response);
            if (error != null && !string.IsNullOrEmpty(error.message)) return error.message;
        }
        catch (ArgumentException)
        {
            // Not JSON (for example a network error message); fall through to the raw text.
        }
        return response;
    }
}

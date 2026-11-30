using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Small Supabase Auth + PostgREST client for the Unity project.
/// Add this component to a persistent GameObject and configure the project URL
/// and anon/publishable key in the Inspector. Never put a service-role key here.
/// </summary>
public class SupabaseBackend : MonoBehaviour
{
    [Header("Supabase project")]
    [SerializeField] private string supabaseUrl;
    [SerializeField] private string anonKey;
    [SerializeField] private int requestTimeoutSeconds = 20;

    private string accessToken;

    /// <summary>Auth user ID of the signed-in account, or null when signed out.</summary>
    public string UserId { get; private set; }

    [Serializable]
    public class BoardRecord
    {
        public string id;
        public string name;
        public string created_at;
    }

    [Serializable]
    public class StickyNoteRecord
    {
        public string id;
        public string board_id;
        public string text;
        public string author_id;
        public string author_name;
        public float color_r;
        public float color_g;
        public float color_b;
        public float color_a;
        public float size_x;
        public float size_y;
        public float font_size;
        public float text_color_r;
        public float text_color_g;
        public float text_color_b;
        public float text_color_a;
        public float position_x;
        public float position_y;
        public string group_id;
        public int vote_count;
        public bool is_locked;
        public bool is_anonymous;
        public long creation_time;
        public string updated_at;
    }

    [Serializable]
    private class Credentials
    {
        public string email;
        public string password;
    }

    [Serializable]
    private class AuthUser
    {
        public string id;
    }

    [Serializable]
    private class AuthSession
    {
        public string access_token;
        public AuthUser user;
        public string error;
        public string msg;
        public string message;
    }

    [Serializable]
    private class BoardArray { public BoardRecord[] items; }
    [Serializable]
    private class NoteArray { public StickyNoteRecord[] items; }

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(supabaseUrl) || string.IsNullOrWhiteSpace(anonKey))
            Debug.LogWarning("Configure the Supabase URL and anon/publishable key on SupabaseBackend.");
    }

    /// <summary>Creates an account. If email confirmation is enabled, the user must confirm before signing in.</summary>
    public void SignUp(string email, string password, Action<bool, string> callback)
    {
        AuthRequest("signup", email, password, callback);
    }

    public void SignIn(string email, string password, Action<bool, string> callback)
    {
        AuthRequest("token?grant_type=password", email, password, callback);
    }

    public void SignOut()
    {
        accessToken = null;
        UserId = null;
    }

    /// <summary>Calls a Postgres function exposed through PostgREST (POST /rest/v1/rpc/{functionName}).</summary>
    public void CallRpc(string functionName, string jsonBody, Action<bool, string> callback)
    {
        Send("POST", "/rest/v1/rpc/" + functionName, string.IsNullOrEmpty(jsonBody) ? "{}" : jsonBody, null,
            callback);
    }

    /// <summary>Runs a GET against a PostgREST path and query, for example "/rest/v1/table?select=*".</summary>
    public void Query(string pathAndQuery, Action<bool, string> callback)
    {
        Send("GET", pathAndQuery, null, null, callback);
    }

    public bool IsSignedIn { get { return !string.IsNullOrEmpty(accessToken); } }

    public void CreateBoard(string name, Action<bool, BoardRecord, string> callback)
    {
        BoardRecord board = new BoardRecord { id = Guid.NewGuid().ToString(), name = name };
        Send("POST", "/rest/v1/boards", JsonUtility.ToJson(board), "return=representation",
            (ok, response) =>
            {
                BoardRecord[] records = ok ? ParseArray<BoardRecord>(response) : new BoardRecord[0];
                callback?.Invoke(ok && records.Length > 0, records.Length > 0 ? records[0] : null,
                    ok ? (records.Length > 0 ? null : "Supabase returned no board record.") : response);
            });
    }

    public void LoadBoards(Action<bool, List<BoardRecord>, string> callback)
    {
        Send("GET", "/rest/v1/boards?select=*&order=created_at.desc", null, null,
            (ok, response) => callback?.Invoke(ok,
                ok ? new List<BoardRecord>(ParseArray<BoardRecord>(response)) : new List<BoardRecord>(),
                ok ? null : response));
    }

    /// <summary>Inserts or updates a note by its stable UUID.</summary>
    public void SaveNote(StickyNoteRecord note, Action<bool, string> callback)
    {
        if (note == null || string.IsNullOrWhiteSpace(note.board_id))
        {
            callback?.Invoke(false, "A note and its board_id are required.");
            return;
        }
        if (string.IsNullOrEmpty(note.id)) note.id = Guid.NewGuid().ToString();
        Send("POST", "/rest/v1/sticky_notes?on_conflict=id", JsonUtility.ToJson(note),
            "resolution=merge-duplicates,return=minimal", (ok, response) => callback?.Invoke(ok, ok ? null : response));
    }

    public void LoadNotes(string boardId, Action<bool, List<StickyNoteRecord>, string> callback)
    {
        if (string.IsNullOrWhiteSpace(boardId))
        {
            callback?.Invoke(false, new List<StickyNoteRecord>(), "A board ID is required.");
            return;
        }
        string query = "/rest/v1/sticky_notes?select=*&board_id=eq." + UnityWebRequest.EscapeURL(boardId) + "&order=creation_time.asc";
        Send("GET", query, null, null,
            (ok, response) => callback?.Invoke(ok,
                ok ? new List<StickyNoteRecord>(ParseArray<StickyNoteRecord>(response)) : new List<StickyNoteRecord>(),
                ok ? null : response));
    }

    public void DeleteNote(string noteId, Action<bool, string> callback)
    {
        if (string.IsNullOrWhiteSpace(noteId))
        {
            callback?.Invoke(false, "A note ID is required.");
            return;
        }
        Send("DELETE", "/rest/v1/sticky_notes?id=eq." + UnityWebRequest.EscapeURL(noteId), null,
            "return=minimal", (ok, response) => callback?.Invoke(ok, ok ? null : response));
    }

    private void AuthRequest(string path, string email, string password, Action<bool, string> callback)
    {
        Credentials credentials = new Credentials { email = email, password = password };
        Send("POST", "/auth/v1/" + path, JsonUtility.ToJson(credentials), null, (ok, response) =>
        {
            if (!ok)
            {
                callback?.Invoke(false, response);
                return;
            }
            AuthSession session = JsonUtility.FromJson<AuthSession>(response);
            if (session != null && !string.IsNullOrEmpty(session.access_token))
            {
                accessToken = session.access_token;
                UserId = session.user != null ? session.user.id : null;
                callback?.Invoke(true, "Signed in.");
            }
            else
            {
                callback?.Invoke(true, "Account created. Check your email if confirmation is enabled, then sign in.");
            }
        });
    }

    private void Send(string method, string path, string body, string prefer, Action<bool, string> callback)
    {
        if (string.IsNullOrWhiteSpace(supabaseUrl) || string.IsNullOrWhiteSpace(anonKey))
        {
            callback?.Invoke(false, "Supabase URL and anon/publishable key are not configured.");
            return;
        }
        StartCoroutine(SendCoroutine(method, path, body, prefer, callback));
    }

    private IEnumerator SendCoroutine(string method, string path, string body, string prefer, Action<bool, string> callback)
    {
        string baseUrl = supabaseUrl.TrimEnd('/');
        using (UnityWebRequest request = new UnityWebRequest(baseUrl + path, method))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            if (body != null)
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.timeout = Mathf.Max(1, requestTimeoutSeconds);
            request.SetRequestHeader("apikey", anonKey);
            request.SetRequestHeader("Authorization", "Bearer " + (string.IsNullOrEmpty(accessToken) ? anonKey : accessToken));
            if (body != null) request.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(prefer)) request.SetRequestHeader("Prefer", prefer);

            yield return request.SendWebRequest();
            bool success = request.result == UnityWebRequest.Result.Success;
            string response = success ? request.downloadHandler.text :
                (string.IsNullOrEmpty(request.downloadHandler.text) ? request.error : request.downloadHandler.text);
            callback?.Invoke(success, response);
        }
    }

    private static T[] ParseArray<T>(string json)
    {
        if (string.IsNullOrEmpty(json) || json == "[]") return new T[0];
        string wrapped = "{\"items\":" + json + "}";
        if (typeof(T) == typeof(BoardRecord)) return (T[])(object)JsonUtility.FromJson<BoardArray>(wrapped).items;
        if (typeof(T) == typeof(StickyNoteRecord)) return (T[])(object)JsonUtility.FromJson<NoteArray>(wrapped).items;
        return new T[0];
    }
}

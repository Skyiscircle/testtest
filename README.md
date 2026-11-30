# IdeationForAll

Unity capstone project for collaborative ideation boards.

## Supabase backend

The Unity project uses Supabase Auth and the PostgREST API to authenticate users and store boards and sticky notes.

### Set up Supabase

1. Create a Supabase project.
2. In the SQL Editor, run [`supabase/migrations/20261128000000_initial_schema.sql`](supabase/migrations/20261128000000_initial_schema.sql) (or apply it with the Supabase CLI).
3. In **Project Settings → API**, copy the Project URL and the anon/publishable key. These are intended for client apps protected by Row Level Security.
4. Open the Unity project, add `SupabaseBackend` to a persistent GameObject (for example, in the main menu scene), and enter the URL and anon/publishable key in its Inspector fields. Keep this object alive across scene changes if needed.
5. Enable/configure email auth in Supabase. Call `SignUp` and `SignIn`; when email confirmation is enabled, a user needs to confirm their address and sign in before accessing data.

**Never place a Supabase `service_role` or secret key in the Unity client.** The migration enables RLS and allows authenticated users to access only boards they own and notes on those boards. The client keeps the access token in memory; users sign in again after restarting the app.

### Connect the Unity menu to Supabase

1. Add `SupabaseWhiteboardConnector` to a GameObject in the main-menu scene. Assign the existing `SupabaseBackend` component, email/password fields, board-name field, board-ID field, board dropdown, and a status TMP text in the Inspector. The UI references are optional if you invoke the public methods from other scripts.
2. Wire UI Button **On Click** events to `SignUp`, `SignIn`, `SignOut`, `RefreshBoards`, `CreateBoard`, `OpenSelectedBoard`, or `OpenBoardById` as appropriate. For direct board IDs, use the board UUID returned from Supabase; access is still enforced by RLS.
3. Set `Board Scene Name` to the exact scene containing the `StickyNoteBoard` component (for example, `DefaultBoard`) and add that scene to Build Settings.
4. Sign in, refresh/select a board, or create one. The connector validates access, opens the selected scene, and displays the saved sticky notes. It keeps the Supabase backend alive across the scene change.
5. To persist notes when your board UI creates or edits them, call `SupabaseWhiteboardConnector.SaveNote(StickyNoteData)` after the change; call `DeleteNote(noteId)` when deleting. The connector maps the existing Unity note data to Supabase columns.

The current SQL policies are owner-only. This connects users to their own saved boards; it does **not** yet provide cross-user sharing or live multiplayer/realtime updates. Those require board membership/share policies and a realtime transport in addition to this persistence flow.

### Online sessions (lobbies)

Migration [`supabase/migrations/20261130090000_online_sessions.sql`](supabase/migrations/20261130090000_online_sessions.sql) adds `game_sessions` and `session_players`. Apply it after the initial schema.

- A signed-in player creates a session with a 6-character join code, and other players join with that code. Sessions hold up to `max_players` (2–16) and move `waiting` → `in_progress` → `closed`.
- Clients can only read sessions they belong to (RLS). All changes go through RPCs (`create_session`, `join_session`, `set_ready`, `start_session`, `leave_session`), so players cannot edit sessions or other players directly. If the host leaves, the session is closed for everyone.

Add `SupabaseSessionService` next to `SupabaseBackend` in the Inspector and assign the backend. Then call:

- `CreateSession(name, maxPlayers, displayName, callback)` → the callback receives the session, including `join_code` to share.
- `JoinSession(code, displayName, callback)`, `SetReady(bool, callback)`, `StartSession(callback)` (host only), and `LeaveSession(callback)`.
- Subscribe to `StateChanged(session, players)` and `Error(message)`. The service polls the session and its players every `Poll Interval Seconds` (default 1.5), so UI should listen to the event rather than query the tables itself.

Polling keeps the first version simple. For lower latency, replace the poll loop with Supabase Realtime.

### Unity API

`SupabaseBackend` exposes coroutine-backed callbacks for `SignUp`, `SignIn`, `SignOut`, `CreateBoard`, `LoadBoards`, `SaveNote`, `LoadNotes`, and `DeleteNote`. Board and note operations require an authenticated session. `SaveNote` inserts or updates by note UUID; `LoadNotes` is scoped to a board ID. Network and PostgREST errors are returned through each callback. `UserId` holds the signed-in user's ID, and `CallRpc` / `Query` send authenticated RPC and GET requests for features such as online sessions.

The `SupabaseWhiteboardConnector` provides menu-facing auth, board-list, create, and connect actions, plus note conversion helpers for the existing `StickyNoteData` model. Users sign in again after restarting the app because the access token is kept in memory.

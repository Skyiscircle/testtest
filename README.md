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

### Unity API

`SupabaseBackend` exposes coroutine-backed callbacks for `SignUp`, `SignIn`, `SignOut`, `CreateBoard`, `LoadBoards`, `SaveNote`, `LoadNotes`, and `DeleteNote`. Board and note operations require an authenticated session. `SaveNote` inserts or updates by note UUID; `LoadNotes` is scoped to a board ID. Network and PostgREST errors are returned through each callback.

Sticky-note records map the Unity note data to flat Postgres columns (color, size, text style, position, author, grouping, and host metadata). The existing board scenes do not yet include sign-in or board-selection UI, so scene buttons should be wired to these methods by the app UI before using the cloud persistence flow.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// UI-facing Supabase account and board connector. Wire the public methods to
/// Unity UI Button onClick events and assign the TMP fields in the Inspector.
/// Keep this component and SupabaseBackend alive while changing scenes.
/// </summary>
public class SupabaseWhiteboardConnector : MonoBehaviour
{
    [Header("Supabase")]
    [SerializeField] private SupabaseBackend backend;

    [Header("Main menu UI")]
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_InputField boardNameInput;
    [SerializeField] private TMP_InputField boardIdInput;
    [SerializeField] private TMP_Dropdown boardsDropdown;
    [SerializeField] private TMP_Text statusText;

    [Header("Board scene")]
    [SerializeField] private string boardSceneName = "DefaultBoard";

    private readonly List<SupabaseBackend.BoardRecord> boards = new List<SupabaseBackend.BoardRecord>();
    private List<SupabaseBackend.StickyNoteRecord> pendingNotes;
    private string pendingBoardId;

    private void Awake()
    {
        if (backend == null)
            backend = FindObjectOfType<SupabaseBackend>();

        if (backend != null)
            DontDestroyOnLoad(backend.gameObject);
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public void SignUp()
    {
        if (!HasBackend()) return;
        if (!ReadCredentials(out string email, out string password)) return;

        SetStatus("Creating account…");
        backend.SignUp(email, password, (ok, message) =>
        {
            SetStatus(ok ? message : "Sign-up failed: " + message);
            if (ok && backend.IsSignedIn)
                RefreshBoards();
        });
    }

    public void SignIn()
    {
        if (!HasBackend()) return;
        if (!ReadCredentials(out string email, out string password)) return;

        SetStatus("Signing in…");
        backend.SignIn(email, password, (ok, message) =>
        {
            SetStatus(ok ? "Signed in. Loading your boards…" : "Sign-in failed: " + message);
            if (ok)
                RefreshBoards();
        });
    }

    public void SignOut()
    {
        if (!HasBackend()) return;
        backend.SignOut();
        boards.Clear();
        if (boardsDropdown != null)
            boardsDropdown.ClearOptions();
        SupabaseBoardSession.CurrentBoardId = null;
        SetStatus("Signed out.");
    }

    public void RefreshBoards()
    {
        if (!HasBackend()) return;
        if (!backend.IsSignedIn)
        {
            SetStatus("Sign in before loading your boards.");
            return;
        }

        SetStatus("Loading your boards…");
        backend.LoadBoards((ok, results, error) =>
        {
            if (!ok)
            {
                SetStatus("Could not load boards: " + error);
                return;
            }

            boards.Clear();
            boards.AddRange(results);
            if (boardsDropdown != null)
            {
                var options = new List<TMP_Dropdown.OptionData>();
                foreach (SupabaseBackend.BoardRecord board in boards)
                    options.Add(new TMP_Dropdown.OptionData(string.IsNullOrEmpty(board.name) ? board.id : board.name));
                boardsDropdown.ClearOptions();
                boardsDropdown.AddOptions(options);
            }
            SetStatus(boards.Count == 0 ? "No boards yet. Create one to get started." : "Loaded " + boards.Count + " board(s).");
        });
    }

    public void CreateBoard()
    {
        if (!HasBackend()) return;
        if (!backend.IsSignedIn)
        {
            SetStatus("Sign in before creating a board.");
            return;
        }

        string name = boardNameInput == null ? "" : boardNameInput.text.Trim();
        if (string.IsNullOrEmpty(name))
        {
            SetStatus("Enter a name for the new board.");
            return;
        }

        SetStatus("Creating board…");
        backend.CreateBoard(name, (ok, board, error) =>
        {
            if (!ok)
            {
                SetStatus("Could not create board: " + error);
                return;
            }
            ConnectToBoard(board.id);
        });
    }

    public void OpenSelectedBoard()
    {
        if (boardsDropdown == null || boards.Count == 0)
        {
            SetStatus("Load your boards and select one first.");
            return;
        }

        int index = Mathf.Clamp(boardsDropdown.value, 0, boards.Count - 1);
        ConnectToBoard(boards[index].id);
    }

    /// <summary>Allows a board UUID to be entered directly; Supabase RLS still checks access.</summary>
    public void OpenBoardById()
    {
        string boardId = boardIdInput == null ? "" : boardIdInput.text.Trim();
        if (string.IsNullOrEmpty(boardId))
        {
            SetStatus("Enter a board ID.");
            return;
        }
        ConnectToBoard(boardId);
    }

    public void ConnectToBoard(string boardId)
    {
        if (!HasBackend()) return;
        if (!backend.IsSignedIn)
        {
            SetStatus("Sign in before connecting to a board.");
            return;
        }
        if (string.IsNullOrWhiteSpace(boardId))
        {
            SetStatus("A board ID is required.");
            return;
        }

        SetStatus("Connecting to board…");
        backend.LoadNotes(boardId, (ok, notes, error) =>
        {
            if (!ok)
            {
                SetStatus("Could not access that board: " + error);
                return;
            }

            pendingBoardId = boardId;
            pendingNotes = notes;
            SupabaseBoardSession.CurrentBoardId = boardId;
            if (SceneManager.GetActiveScene().name == boardSceneName)
            {
                PopulateActiveBoard();
            }
            else
            {
                SceneManager.LoadScene(boardSceneName);
            }
        });
    }

    /// <summary>Persist the current sticky-note data after creating or editing it.</summary>
    public void SaveNote(StickyNoteData data)
    {
        if (!HasBackend() || data == null) return;
        string boardId = SupabaseBoardSession.CurrentBoardId;
        if (string.IsNullOrEmpty(boardId))
        {
            SetStatus("Connect to a board before saving notes.");
            return;
        }

        Color color = data.color;
        Color textColor = data.textColor;
        var record = new SupabaseBackend.StickyNoteRecord
        {
            id = string.IsNullOrEmpty(data.noteId) ? System.Guid.NewGuid().ToString() : data.noteId,
            board_id = boardId,
            text = data.text ?? "",
            author_id = data.authorId ?? "",
            author_name = data.authorName ?? "",
            color_r = color.r, color_g = color.g, color_b = color.b, color_a = color.a,
            size_x = data.size.x, size_y = data.size.y, font_size = data.fontSize,
            text_color_r = textColor.r, text_color_g = textColor.g, text_color_b = textColor.b, text_color_a = textColor.a,
            position_x = data.boardPosition.x, position_y = data.boardPosition.y,
            group_id = data.groupId ?? "", vote_count = data.voteCount,
            is_locked = data.isLocked, is_anonymous = data.isAnonymous,
            creation_time = data.creationTime
        };

        data.noteId = record.id;
        backend.SaveNote(record, (ok, error) => SetStatus(ok ? "Note saved." : "Could not save note: " + error));
    }

    public void DeleteNote(string noteId)
    {
        if (!HasBackend()) return;
        backend.DeleteNote(noteId, (ok, error) => SetStatus(ok ? "Note deleted." : "Could not delete note: " + error));
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == boardSceneName && !string.IsNullOrEmpty(SupabaseBoardSession.CurrentBoardId))
        {
            if (pendingNotes == null)
                ConnectToBoard(SupabaseBoardSession.CurrentBoardId);
            else
                PopulateActiveBoard();
        }
    }

    private void PopulateActiveBoard()
    {
        StickyNoteBoard board = FindObjectOfType<StickyNoteBoard>();
        if (board == null)
        {
            SetStatus("Connected, but this scene has no StickyNoteBoard component.");
            pendingNotes = null;
            return;
        }

        List<SupabaseBackend.StickyNoteRecord> notes = pendingNotes;
        pendingNotes = null;
        if (notes != null)
        {
            foreach (SupabaseBackend.StickyNoteRecord record in notes)
            {
                var data = new StickyNoteData(
                    record.text,
                    new Color(record.color_r, record.color_g, record.color_b, record.color_a),
                    new Vector2(record.position_x, record.position_y),
                    new Vector2(record.size_x, record.size_y))
                {
                    noteId = record.id,
                    authorId = record.author_id,
                    authorName = record.author_name,
                    fontSize = record.font_size,
                    textColor = new Color(record.text_color_r, record.text_color_g, record.text_color_b, record.text_color_a),
                    groupId = record.group_id,
                    voteCount = record.vote_count,
                    isLocked = record.is_locked,
                    isAnonymous = record.is_anonymous,
                    creationTime = record.creation_time
                };
                board.PlaceNote(data);
            }
        }
        SetStatus("Connected to board. Loaded " + (notes == null ? 0 : notes.Count) + " note(s).");
    }

    private bool ReadCredentials(out string email, out string password)
    {
        email = emailInput == null ? "" : emailInput.text.Trim();
        password = passwordInput == null ? "" : passwordInput.text;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            SetStatus("Enter your email and password.");
            return false;
        }
        return true;
    }

    private bool HasBackend()
    {
        if (backend != null) return true;
        backend = FindObjectOfType<SupabaseBackend>();
        if (backend != null) return true;
        SetStatus("SupabaseBackend is missing. Add and configure it in the main menu scene.");
        return false;
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
        Debug.Log("[Supabase whiteboard] " + message);
    }
}

/// <summary>Board selected in the menu and kept while Unity changes scenes.</summary>
public static class SupabaseBoardSession
{
    public static string CurrentBoardId { get; set; }
}

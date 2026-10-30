
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StickyNoteHUD : MonoBehaviour
{
    private Vector2 defaultPosition;

    [Header("Note References")]
    public RectTransform noteEditor;
    public Image noteBackground;
    public TMP_InputField noteInput;

    [Header("Resize Settings")]
    public Vector2 defaultSize = new Vector2(180, 180);
    public Vector2 minimumSize = new Vector2(100, 100);
    public Vector2 maximumSize = new Vector2(400, 400);

    [Header("Colors")]
    public Color[] noteColors =
    {
        new Color32(255, 241, 118, 255),
        new Color32(244, 143, 177, 255),
        new Color32(129, 212, 250, 255),
        new Color32(165, 214, 167, 255)
    };

    public Color CurrentColor { get; private set; }

    public Vector2 CurrentSize
    {
        get { return noteEditor.sizeDelta; }
    }

    public string CurrentText
    {
        get { return noteInput.text; }
    }

    private void Start()
    {
        defaultPosition = noteEditor.anchoredPosition;

        ResetNote();
    }

    public void ResetNote()
    {
        noteInput.SetTextWithoutNotify("");

        noteEditor.anchoredPosition = defaultPosition;

        noteEditor.sizeDelta = defaultSize;

        CurrentColor = noteColors[0];
        noteBackground.color = CurrentColor;
    }

    public void SetColor(int index)
    {
        if (index < 0 || index >= noteColors.Length)
            return;

        CurrentColor = noteColors[index];
        noteBackground.color = CurrentColor;
    }

    public void ResizeNote(Vector2 change)
    {
        Vector2 newSize = noteEditor.sizeDelta;

        newSize.x += change.x;
        newSize.y -= change.y;

        newSize.x = Mathf.Clamp(
            newSize.x,
            minimumSize.x,
            maximumSize.x
        );

        newSize.y = Mathf.Clamp(
            newSize.y,
            minimumSize.y,
            maximumSize.y
        );

        noteEditor.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            newSize.x
        );

        noteEditor.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            newSize.y
        );
    }

    public void ResetPosition(Vector2 position)
    {
        noteEditor.anchoredPosition = defaultPosition;
    }
}
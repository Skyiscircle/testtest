using UnityEngine;
using TMPro;

public class StickyNoteHUDPin : MonoBehaviour
{
    public GameObject hudPanel;
    public StickyNoteHUD hud;
    public StickyNoteBoard board;
    public Camera boardCamera;

    public void PinNote()
    {
        if (hud == null || board == null || boardCamera == null)
            return;

        if (string.IsNullOrWhiteSpace(hud.CurrentText))
            return;

        Vector2 screenPosition =
            RectTransformUtility.WorldToScreenPoint(
                null,
                hud.noteEditor.position
            );

        if (!board.TryGetBoardPosition(
            screenPosition,
            out Vector2 boardPosition))
        {
            Debug.Log("Note is outside the board.");
            return;
        }

        Canvas canvas = hud.GetComponentInParent<Canvas>();

        float worldUnitsPerPixel =
            (2f * boardCamera.orthographicSize) /
            boardCamera.pixelHeight;

        Vector2 screenSize =
            hud.noteEditor.rect.size * canvas.scaleFactor;

        Vector2 worldSize =
            screenSize * worldUnitsPerPixel;

        StickyNoteData data = new StickyNoteData(
            hud.CurrentText,
            hud.CurrentColor,
            boardPosition,
            worldSize
        );

        // Transfer the HUD's current text formatting.
        TMP_Text hudText = hud.noteInput.textComponent;

        data.fontSize = hudText.fontSize;
        data.textColor = hudText.color;
        data.alignment = hudText.alignment;

        StickyNoteView placedNote = board.PlaceNote(data);

        if (placedNote != null)
        {
            hud.ResetNote();

            if (hudPanel != null)
            {
                hudPanel.SetActive(false);
            }
        }
        else
        {
            Debug.LogWarning("Note placement failed. HUD will remain open.");
        }
    }
}
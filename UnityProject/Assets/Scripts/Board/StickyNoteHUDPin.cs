using UnityEngine;

public class StickyNoteHUDPin : MonoBehaviour
{
    public StickyNoteHUD hud;
    public StickyNoteBoard board;
    public Camera boardCamera;

    public void PinNote()
    {
        if (hud == null || board == null || boardCamera == null)
        {
            Debug.LogWarning("HUD, Board, or Board Camera is missing.");
            return;
        }

        if (string.IsNullOrWhiteSpace(hud.CurrentText))
        {
            Debug.Log("Cannot pin an empty note.");
            return;
        }

        // Get the center of the HUD note in screen coordinates.
        Vector2 screenPosition =
            RectTransformUtility.WorldToScreenPoint(
                null,
                hud.noteEditor.position
            );

        // Convert the screen position into board-local coordinates.
        if (!board.TryGetBoardPosition(
            screenPosition,
            out Vector2 boardPosition))
        {
            Debug.Log("The note is not positioned over the board.");
            return;
        }

        // Convert HUD dimensions into board world dimensions.
        Canvas canvas = hud.GetComponentInParent<Canvas>();

        float worldUnitsPerPixel =
            (2f * boardCamera.orthographicSize) /
            boardCamera.pixelHeight;

        Vector2 screenSize =
            hud.noteEditor.rect.size * canvas.scaleFactor;

        Vector2 worldSize =
            screenSize * worldUnitsPerPixel;

        // Create an independent board note.
        board.PlaceNote(
            hud.CurrentText,
            hud.CurrentColor,
            boardPosition,
            worldSize
        );

        hud.ResetNote();
    }
}
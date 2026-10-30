using UnityEngine;
using UnityEngine.EventSystems;

public class StickyNoteHUDResize :
    MonoBehaviour, IBeginDragHandler, IDragHandler
{
    public StickyNoteHUD hud;
    public RectTransform workspace;
    public Canvas canvas;

    private Vector2 previousPosition;

    public void OnBeginDrag(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            workspace,
            eventData.position,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : canvas.worldCamera,
            out previousPosition
        );
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            workspace,
            eventData.position,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null : canvas.worldCamera,
            out Vector2 currentPosition))
        {
            return;
        }

        Vector2 change = currentPosition - previousPosition;

        hud.ResizeNote(change);

        previousPosition = currentPosition;
    }
}
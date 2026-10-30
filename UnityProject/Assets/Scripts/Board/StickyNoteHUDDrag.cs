using UnityEngine;
using UnityEngine.EventSystems;

public class StickyNoteHUDDrag : MonoBehaviour,
    IBeginDragHandler, IDragHandler
{
    public RectTransform noteEditor;
    public RectTransform workspace;

    private Vector2 pointerOffset;

    public void OnBeginDrag(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            workspace,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 pointerPosition
        );

        pointerOffset = noteEditor.anchoredPosition - pointerPosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (noteEditor == null || workspace == null)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            workspace,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 pointerPosition
        );

        noteEditor.anchoredPosition = pointerPosition + pointerOffset;
    }
}
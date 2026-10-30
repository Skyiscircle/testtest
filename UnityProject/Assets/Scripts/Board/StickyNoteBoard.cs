using System.Collections.Generic;
using UnityEngine;

public class StickyNoteBoard : MonoBehaviour
{
    public Camera boardCamera;
    public BoxCollider2D boardArea;
    public Transform notesParent;
    public GameObject notePrefab;

    public float gridSize = 1f;
    public float noteZOffset = -0.1f;

    public List<BoardSectionData> sections =
        new List<BoardSectionData>();

    public bool TryGetBoardPosition(
        Vector2 screenPosition,
        out Vector2 localPosition)
    {
        localPosition = Vector2.zero;

        if (boardCamera == null || boardArea == null)
            return false;

        Ray ray = boardCamera.ScreenPointToRay(screenPosition);
        Plane boardPlane = new Plane(
            transform.forward, transform.position);

        if (!boardPlane.Raycast(ray, out float distance))
            return false;

        Vector3 worldPoint = ray.GetPoint(distance);

        if (!boardArea.OverlapPoint(worldPoint))
            return false;

        Vector3 localPoint =
            transform.InverseTransformPoint(worldPoint);

        localPosition = new Vector2(
            localPoint.x,
            localPoint.y
        );

        return true;
    }

    public Vector2 SnapToGrid(Vector2 localPosition)
    {
        if (gridSize <= 0f)
            return localPosition;

        return new Vector2(
            Mathf.Round(localPosition.x / gridSize) * gridSize,
            Mathf.Round(localPosition.y / gridSize) * gridSize
        );
    }

    public BoardSectionData GetSectionAt(Vector2 localPosition)
    {
        foreach (BoardSectionData section in sections)
        {
            if (section.localRect.Contains(localPosition))
                return section;
        }

        return null;
    }

    public StickyNoteView PlaceNote(
        string text,
        Color color,
        Vector2 localPosition,
        Vector2 size)
    {
        localPosition = SnapToGrid(localPosition);

        BoardSectionData section = GetSectionAt(localPosition);

        string sectionId = section != null
            ? section.sectionId
            : "";

        string label = section != null
            ? section.label
            : "";

        StickyNoteData data = new StickyNoteData(
            text,
            color,
            localPosition,
            size,
            sectionId
        );

        Vector3 worldPosition = transform.TransformPoint(
            new Vector3(localPosition.x, localPosition.y, -0.1f)
        );

    if (notePrefab == null)
    {
        Debug.LogError("Sticky Note Prefab is not assigned!");
        return null;
    }

    GameObject noteObject = Instantiate(
        notePrefab,
        worldPosition,
        transform.rotation,
        notesParent
    );

    StickyNoteView note = noteObject.GetComponent<StickyNoteView>();

    if (note == null)
    {
        Debug.LogError("The assigned prefab does not have a StickyNoteView component!");
        Destroy(noteObject);
        return null;
    }

    note.SetData(data, label);

    return note;
    }
}
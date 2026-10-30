using System;
using UnityEngine;

[Serializable]
public class StickyNoteData
{
    public string noteId;
    public string text;
    public Color color;

    public Vector2 boardPosition;
    public Vector2 size;
    public string sectionId;

    public StickyNoteData(
        string text,
        Color color,
        Vector2 boardPosition,
        Vector2 size,
        string sectionId)
    {
        noteId = Guid.NewGuid().ToString();
        this.text = text;
        this.color = color;
        this.boardPosition = boardPosition;
        this.size = size;
        this.sectionId = sectionId;
    }
}
using System;
using UnityEngine;
using TMPro;

[Serializable]
public class StickyNoteData
{
    // Identification
    public string noteId;
    public string authorId;
    public string authorName;

    // Content
    public string text;

    // Appearance
    public Color color;
    public Vector2 size;
    public float fontSize;
    public Color textColor;
    public TextAlignmentOptions alignment;

    // Board information
    public Vector2 boardPosition;
    public string groupId;

    // Host metadata
    public int voteCount;
    public bool isLocked;
    public bool isAnonymous;
    public long creationTime;

    public StickyNoteData(
        string text,
        Color color,
        Vector2 boardPosition,
        Vector2 size)
    {
        noteId = Guid.NewGuid().ToString();

        this.text = text;
        this.color = color;
        this.boardPosition = boardPosition;
        this.size = size;

        authorId = "";
        authorName = "";

        fontSize = 18f;
        textColor = Color.black;
        alignment = TextAlignmentOptions.TopLeft;

        groupId = "";

        voteCount = 0;
        isLocked = false;
        isAnonymous = false;

        creationTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
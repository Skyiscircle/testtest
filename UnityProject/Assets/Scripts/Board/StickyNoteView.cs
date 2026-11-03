using System;
using UnityEngine;
using TMPro;

public class StickyNoteView : MonoBehaviour
{
    public SpriteRenderer noteBackground;
    public TMP_Text noteText;

    public StickyNoteData noteData;

    public void SetData(StickyNoteData data)
    {
        if (data == null)
        {
            Debug.LogError("StickyNoteView received null data!");
            return;
        }

        noteData = data;

        // Update background.
        if (noteBackground != null)
        {
            noteBackground.color = data.color;
        }

        // Update text.
        if (noteText != null)
        {
            noteText.text = data.text;
            noteText.fontSize = data.fontSize;
            noteText.color = data.textColor;
            noteText.alignment = data.alignment;
        }

        // Update dimensions.
        transform.localScale = new Vector3(
            data.size.x,
            data.size.y,
            1f
        );
    }
}
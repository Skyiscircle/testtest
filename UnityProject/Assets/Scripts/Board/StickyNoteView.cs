using UnityEngine;
using TMPro;

public class StickyNoteView : MonoBehaviour
{
    public SpriteRenderer noteBackground;
    public TMP_Text noteText;
    public TMP_Text sectionLabel;

    private StickyNoteData noteData;

    public void SetData(StickyNoteData data, string label)
    {
        if (data == null)
        {
            Debug.LogError("StickyNoteView received null data!");
            return;
        }

        noteData = data;

        Debug.Log("Setting note text: " + data.text);
        Debug.Log("Setting note color: " + data.color);

        // Update background color.
        if (noteBackground != null)
        {
            noteBackground.color = data.color;
        }
        else
        {
            Debug.LogError("Note Background reference is missing!");
        }

        // Update note text.
        if (noteText != null)
        {
            noteText.text = data.text;
        }
        else
        {
            Debug.LogError("Note Text reference is missing!");
        }

        // Update section label.
        if (sectionLabel != null)
        {
            sectionLabel.text = label;
            sectionLabel.gameObject.SetActive(
                !string.IsNullOrEmpty(label)
            );
        }

        // Update note size.
        transform.localScale = new Vector3(
            data.size.x,
            data.size.y,
            1f
        );
    }
}
using System;
using UnityEngine;

[Serializable]
public class BoardSectionData
{
    public string sectionId;
    public string label;
    public Rect localRect;
    public Color color;

    public BoardSectionData(
        string label,
        Rect localRect,
        Color color)
    {
        sectionId = Guid.NewGuid().ToString();
        this.label = label;
        this.localRect = localRect;
        this.color = color;
    }
}

using UnityEngine;

public class NoteSpawner : MonoBehaviour
{
    [SerializeField] private GameObject stickyNotePrefab;
    [SerializeField] private Transform canvasTransform;

    public void SpawnNote()
    {
        GameObject newNote = Instantiate(stickyNotePrefab, canvasTransform);
        RectTransform rect = newNote.GetComponent<RectTransform>();
        // Spawn centered with slight random offset
        rect.anchoredPosition = new Vector2(Random.Range(-50f, 50f), Random.Range(-50f, 50f));
    }
}
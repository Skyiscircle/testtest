using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class BoardCameraController : MonoBehaviour
{
    public Transform boardCenter;

    public float panSpeed = 1f;
    public float zoomSpeed = 0.75f;

    public float minZoom = 2.5f;
    public float maxZoom = 9f;
    public float startingZoom = 4f;

    private Camera boardCamera;
    private Vector2 previousMousePosition;
    private bool isPanning;

    void Start()
    {
        boardCamera = GetComponent<Camera>();
        boardCamera.orthographic = true;

        if (boardCenter != null)
        {
            transform.position = new Vector3(
                boardCenter.position.x,
                boardCenter.position.y,
                transform.position.z
            );
        }

        boardCamera.orthographicSize = Mathf.Clamp(
            startingZoom,
            minZoom,
            maxZoom
        );
    }

    void Update()
    {
        HandlePan();
        HandleZoom();
    }

    void HandlePan()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.middleButton.wasPressedThisFrame)
        {
            isPanning = true;
            previousMousePosition =
                Mouse.current.position.ReadValue();
        }

        if (Mouse.current.middleButton.wasReleasedThisFrame)
        {
            isPanning = false;
        }

        if (!isPanning)
            return;

        Vector2 currentMousePosition =
            Mouse.current.position.ReadValue();

        Vector2 mouseDifference =
            currentMousePosition - previousMousePosition;

        Vector3 movement = new Vector3(
            mouseDifference.x,
            mouseDifference.y,
            0f
        );

        transform.Translate(
            -movement * panSpeed *
            boardCamera.orthographicSize /
            boardCamera.pixelHeight,
            Space.Self
        );

        previousMousePosition = currentMousePosition;
    }

    void HandleZoom()
    {
        if (Mouse.current == null)
            return;

        float scroll =
            Mouse.current.scroll.ReadValue().y / 120f;

        if (Mathf.Abs(scroll) < 0.01f)
            return;

        // Find the board position underneath the cursor.
        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Vector3 worldPositionBefore =
            boardCamera.ScreenToWorldPoint(
                new Vector3(
                    mousePosition.x,
                    mousePosition.y,
                    -transform.position.z
                )
            );

        float newZoom =
            boardCamera.orthographicSize - scroll * zoomSpeed;

        newZoom = Mathf.Clamp(newZoom, minZoom, maxZoom);

        boardCamera.orthographicSize = newZoom;

        // Find the new board position underneath the cursor.
        Vector3 worldPositionAfter =
            boardCamera.ScreenToWorldPoint(
                new Vector3(
                    mousePosition.x,
                    mousePosition.y,
                    -transform.position.z
                )
            );

        // Move the camera to keep the original point under the cursor.
        Vector3 difference =
            worldPositionBefore - worldPositionAfter;

        transform.position += difference;
    }
}
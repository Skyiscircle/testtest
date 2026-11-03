using UnityEngine;
using UnityEngine.InputSystem;

public class MenuController : MonoBehaviour
{
    public GameObject menuPanel;
    public GameObject hudPanel;

    private bool menuOpen = false;

    void Start()
    {
        menuPanel.SetActive(false);
        menuOpen = false;
    }

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (menuOpen)
                CloseMenu();
            else
                OpenMenu();
        }
    }

    public void OpenMenu()
    {
        if (menuOpen)
            return;

        menuOpen = true;

        menuPanel.SetActive(true);
        hudPanel.SetActive(false);
    }

    public void CloseMenu()
    {
        if (!menuOpen)
            return;

        menuOpen = false;

        menuPanel.SetActive(false);
        hudPanel.SetActive(true);
    }
}
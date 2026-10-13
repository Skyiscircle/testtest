using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void CreateBoard()
    {
        SceneManager.LoadSceneAsync(1);
    }

    public void ExitApp()
    {
        Application.Quit();
    }
}

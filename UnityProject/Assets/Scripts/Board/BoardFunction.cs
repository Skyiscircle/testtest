using UnityEngine;
using UnityEngine.SceneManagement;

public class BoardFunction : MonoBehaviour
{
    public void EscapeKey()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SceneManager.LoadSceneAsync(0);
        }
    }

    public void Exit()
    {
        Application.Quit();
    }
}

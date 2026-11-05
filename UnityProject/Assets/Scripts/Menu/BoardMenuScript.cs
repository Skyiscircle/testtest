using UnityEngine;
using UnityEngine.SceneManagement;

public class BoardMenu : MonoBehaviour
{
    public void ExitToMenu()
    {
        SceneManager.LoadSceneAsync(0);
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

public class BoardMenu : MonoBehaviour
{
    public void CreateBoard()
    {
        SceneManager.LoadSceneAsync(0);
    }
}

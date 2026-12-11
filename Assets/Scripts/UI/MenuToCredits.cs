using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuToCredits: MonoBehaviour
{
    public string sceneName;

    public void LoadScene()
    {
        SceneManager.LoadScene(sceneName);
    }
}

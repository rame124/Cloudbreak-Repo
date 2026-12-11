using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{

    [SerializeField] private EventSystem eventSystem;
    
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject controlsPanel;

    [Header("Scene")]
    public string gameSceneName = "Game";
    
    [Header("First Buttons")]
    [SerializeField] private GameObject mainMenuButton;
    [SerializeField] private GameObject settingsButton;
    [SerializeField] private GameObject controlsButton;

    private void Start()
    {

        eventSystem.firstSelectedGameObject = mainMenuButton;
        
        mainMenuPanel.SetActive(true);
        settingsPanel.SetActive(false);
        controlsPanel.SetActive(false);
    }

    public void StartGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void LoadGolem() => SceneManager.LoadScene("Golem Boss");

    // Settings
    public void OpenSettings()
    {
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
        eventSystem.firstSelectedGameObject = settingsButton;
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
        eventSystem.firstSelectedGameObject = mainMenuButton;
    }

    // Controls
    public void OpenControls()
    {
        mainMenuPanel.SetActive(false);
        controlsPanel.SetActive(true);
        eventSystem.firstSelectedGameObject = controlsButton;
    }

    public void CloseControls()
    {
        controlsPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
        eventSystem.firstSelectedGameObject = mainMenuButton;
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
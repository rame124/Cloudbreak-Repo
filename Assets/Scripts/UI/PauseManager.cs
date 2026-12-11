using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{

    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private GameObject pauseFirstButton;
    [SerializeField] private GameObject settingsFirstButton;
    [SerializeField] private GameObject controlsFirstButton;
        
    public GameObject pauseMenu;
    public GameObject settingsMenu;
	public GameObject controls;

    private bool isPaused;

    private InputAction pause;
	private bool inputBlocked;
	/*public PlayerAttack characterCombat;
	public DragonCombat dragonCombat;*/

    public static Action OnPause;

    private void Start()
    {
        pauseMenu.SetActive(false);
        settingsMenu.SetActive(false);
		controls.SetActive(false);
        
        
    }

    private void OnEnable()
    {
        pause = InputSystem.actions["Pause"];

        pause.performed += TogglePause;
        
        EnableInput();
    }

    private void OnDisable()
    {
        pause.performed -= TogglePause;
    }

    /*private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsMenu.activeSelf)
            {
                CloseSettings();
            }
            else
            {
                TogglePause();
            }
        }
    }*/

    public void TogglePause(InputAction.CallbackContext context)
    {
		if (inputBlocked)
		{
    		return;
		}
        
        if (settingsMenu.activeSelf)
        {
            CloseSettings();
            return;
        }

        if (controls.activeSelf)
        {
            CloseControls();
            return;
        }
        
        isPaused = !isPaused;
        OnPause?.Invoke();

        eventSystem.SetSelectedGameObject(pauseFirstButton);
        pauseMenu.SetActive(isPaused);

        Time.timeScale = isPaused ? 0f : 1f;

        Cursor.lockState =
            isPaused ? CursorLockMode.None
                : CursorLockMode.Locked;

        Cursor.visible = isPaused;

        if (isPaused)
        {
            inputActions.FindActionMap("Player").Disable();
            inputActions.FindActionMap("Dragon").Disable();
        }
        else
        {
            EnableInput();
        }
    }

    private void EnableInput()
    {
        inputActions.FindActionMap("Player").Enable();
        inputActions.FindActionMap("Dragon").Enable();
    }

    public void ResumeGame()
    {
        TogglePause(default);
    }

    public void OpenSettings()
    {
        eventSystem.SetSelectedGameObject(settingsFirstButton);
        pauseMenu.SetActive(false);
        settingsMenu.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsMenu.SetActive(false);

        if (isPaused)
        {
            eventSystem.SetSelectedGameObject(pauseFirstButton);
            pauseMenu.SetActive(true);
        }
    }

 	public void OpenControls()
    {
        eventSystem.SetSelectedGameObject(controlsFirstButton);
        pauseMenu.SetActive(false);
        controls.SetActive(true);
    }

    public void CloseControls()
    {
        controls.SetActive(false);

        if (isPaused)
        {
            eventSystem.SetSelectedGameObject(pauseFirstButton);
            pauseMenu.SetActive(true);
        }
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        
        EnableInput();

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    public void BackToMainMenu()
    {
        Time.timeScale = 1f;
        
        EnableInput();

        SceneManager.LoadScene("MainMenu");
    }

	/*private System.Collections.IEnumerator BlockInput()
	{
    	inputBlocked = true;

    	yield return new WaitForSecondsRealtime(0.2f);

    	inputBlocked = false;
	}*/

}
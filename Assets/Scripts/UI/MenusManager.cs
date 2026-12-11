using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenusManager : MonoBehaviour
{
    [Header("Menus")]
    public GameObject mainMenu;      // Menus/MainMenu
    public GameObject pauseMenu;     // Menus/PauseMenu
    public GameObject settingsMenu;  // Menus/Settings 
	public GameObject gameHUD;		 // Menus/HUD

    [Header("Audio")]
    public AudioMixer mixer;
    public Slider volumeSlider;
	public AudioSource audioSource;
    public AudioClip clickSound;

	[Header("Camera")]
	public Slider mouseXSlider;
	public Slider mouseYSlider;
	public Slider mouseScaleSlider;

	public Slider controllerXSlider;
	public Slider controllerYSlider;
	public Slider controllerScaleSlider;

	public CameraAdjuster cameraAdjuster;

	//public CameraAdjuster cameraAdjuster;

	private InputAction pauseAction;

    bool isPaused = false;

    void Awake() 
	{
		
    	mainMenu.SetActive(true);
    	pauseMenu.SetActive(false);
    	settingsMenu.SetActive(false);
    	gameHUD.SetActive(false);
    	Time.timeScale = 0f;

    	// Load saved volume
    	float savedVolume = PlayerPrefs.GetFloat("MasterVolume", 0.75f);
    	volumeSlider.value = savedVolume;
    	mixer.SetFloat("MasterVolume", Mathf.Log10(savedVolume) * 20);

    	// Load saved mouse sensitivity
    	mouseXSlider.value = PlayerPrefs.GetFloat("MouseX", 10f);
    	mouseYSlider.value = PlayerPrefs.GetFloat("MouseY", 10f);
    	mouseScaleSlider.value = PlayerPrefs.GetFloat("MouseScale", 5f);

    	// Load saved controller sensitivity
    	controllerXSlider.value = PlayerPrefs.GetFloat("ControllerX", 40f);
    	controllerYSlider.value = PlayerPrefs.GetFloat("ControllerY", 36f);
    	controllerScaleSlider.value = PlayerPrefs.GetFloat("ControllerScale", 1f);

    	// Apply sensitivity to CameraAdjuster immediately
    	cameraAdjuster.SetMouseSensitivity(
        	mouseXSlider.value,
        	mouseYSlider.value,
        	mouseScaleSlider.value
    	);

    	cameraAdjuster.SetControllerSensitivity(
        	controllerXSlider.value,
        	controllerYSlider.value,
        	controllerScaleSlider.value
    	);
	}

	private void OnEnable()
	{
		pauseAction = InputSystem.actions["Pause"];
		pauseAction.performed += TogglePause;
	}

	private void OnDisable()
	{
		pauseAction.performed -= TogglePause;
	}

	public void StartGame()
    {
        mainMenu.SetActive(false);
		gameHUD.SetActive(true);
        Time.timeScale = 1f;
    }

    public void TogglePause(InputAction.CallbackContext callbackContext)
    {
        // If main menu is open, ignore pause input
        if (mainMenu.activeSelf)
            return;

        // If settings menu is open, ignore pause input
        if (settingsMenu.activeSelf)
            return;

        if (!isPaused)
        {
            pauseMenu.SetActive(true);
            Time.timeScale = 0f;
            isPaused = true;
        }
        else
        {
            pauseMenu.SetActive(false);
            Time.timeScale = 1f;
            isPaused = false;
        }
    }

    // -------------------------
    // SETTINGS MENU
    // -------------------------

    public void OpenSettings()
    {
        pauseMenu.SetActive(false);
        mainMenu.SetActive(false);
        settingsMenu.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsMenu.SetActive(false);

        // Return to pause menu if game is running
        if (isPaused)
            pauseMenu.SetActive(true);
        else
            mainMenu.SetActive(true);
    }

    public void OnVolumeChanged(float value)
    {
        mixer.SetFloat("MasterVolume", Mathf.Log10(value) * 20);
        PlayerPrefs.SetFloat("MasterVolume", value);
    }

    // -------------------------
    // LEVEL FLOW
    // -------------------------

    public void EndLevel()
    {
        pauseMenu.SetActive(true);
        Time.timeScale = 0f;
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void BackToMenu()
    {
        pauseMenu.SetActive(false);
        settingsMenu.SetActive(false);
        mainMenu.SetActive(true);
        Time.timeScale = 0f;
    }

    public void QuitGame()
    {
        Application.Quit();
    }

	public void OnMouseSensitivityChanged()
	{
    	cameraAdjuster.SetMouseSensitivity(
        	mouseXSlider.value,
        	mouseYSlider.value,
        	mouseScaleSlider.value
    	);

    	PlayerPrefs.SetFloat("MouseX", mouseXSlider.value);
    	PlayerPrefs.SetFloat("MouseY", mouseYSlider.value);
    	PlayerPrefs.SetFloat("MouseScale", mouseScaleSlider.value);
	}

	public void OnControllerSensitivityChanged()
	{
    	cameraAdjuster.SetControllerSensitivity(
        	controllerXSlider.value,
        	controllerYSlider.value,
        	controllerScaleSlider.value
    	);

    	PlayerPrefs.SetFloat("ControllerX", controllerXSlider.value);
    	PlayerPrefs.SetFloat("ControllerY", controllerYSlider.value);
    	PlayerPrefs.SetFloat("ControllerScale", controllerScaleSlider.value);
	}

	public void PlayClickSound()
    {
        audioSource.PlayOneShot(clickSound);
    }
}
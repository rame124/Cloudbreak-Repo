using UnityEngine;
using UnityEngine.UI;

public class Settings : MonoBehaviour
{
    
    [Header("Input Gains")]
    [SerializeField] private float lookOrbitXMouse = 10f;
    [SerializeField] private float lookOrbitXController = 40f;
    [SerializeField] private float lookOrbitYMouse = 10f;
    [SerializeField] private float lookOrbitYController = 36f;
    [SerializeField] private float orbitScaleMouse = 5f;
    [SerializeField] private float orbitScaleController = 1f;
    
    [Header("Audio")]
    public Slider volumeSlider;

    [Header("Camera")]
    public Slider mouseXSlider;
    public Slider mouseYSlider;
    public Slider mouseScaleSlider;

    public Slider controllerXSlider;
    public Slider controllerYSlider;
    public Slider controllerScaleSlider;

    public CameraAdjuster cameraAdjuster;

    private void Awake()
    {
        LoadSettings();
    }

    private void LoadSettings()
    {
        float savedVolume =
            PlayerPrefs.GetFloat("MasterVolume", 0.75f);

        volumeSlider.value = savedVolume;
        AudioListener.volume = savedVolume/100f;

        mouseXSlider.value =
            PlayerPrefs.GetFloat("MouseX", 10f);

        mouseYSlider.value =
            PlayerPrefs.GetFloat("MouseY", 10f);

        mouseScaleSlider.value =
            PlayerPrefs.GetFloat("MouseScale", 5f);

        controllerXSlider.value =
            PlayerPrefs.GetFloat("ControllerX", 40f);

        controllerYSlider.value =
            PlayerPrefs.GetFloat("ControllerY", 36f);

        controllerScaleSlider.value =
            PlayerPrefs.GetFloat("ControllerScale", 1f);

        if (cameraAdjuster != null)
        {
            OnControllerSensitivityChanged();

            OnMouseSensitivityChanged();
        }
    }

    public void OnVolumeChanged(float value)
    {
        AudioListener.volume = value/100f;

        PlayerPrefs.SetFloat(
            "MasterVolume",
            value
        );
    }

    public void OnMouseSensitivityChanged()
    {
        if (cameraAdjuster != null)
        {
            cameraAdjuster.SetMouseSensitivity(
                mouseXSlider.value,
                mouseYSlider.value,
                mouseScaleSlider.value
            );
        }

        PlayerPrefs.SetFloat("MouseX", mouseXSlider.value);
        PlayerPrefs.SetFloat("MouseY", mouseYSlider.value);
        PlayerPrefs.SetFloat("MouseScale", mouseScaleSlider.value);
    }

    public void OnControllerSensitivityChanged()
    {
        if (cameraAdjuster != null)
        {
            cameraAdjuster.SetControllerSensitivity(
                controllerXSlider.value,
                controllerYSlider.value,
                controllerScaleSlider.value
            );
        }

        PlayerPrefs.SetFloat("ControllerX", controllerXSlider.value);
        PlayerPrefs.SetFloat("ControllerY", controllerYSlider.value);
        PlayerPrefs.SetFloat("ControllerScale", controllerScaleSlider.value);
    }
}
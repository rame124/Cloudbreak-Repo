/* Summary
 * This script listens for changes to input systems (gamepad/keyboard and mouse) and to active
 * cameras. If it detects a change to either, it updates the settings for the active camera to
 * reflect the change.
 * Authored by Britt Boughan 10/19/2026
 * UpdateControls() was built with assistance from Unity forums
 */

using Unity.Cinemachine;
using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(CinemachineBrain))]
public class CameraAdjuster : MonoBehaviour
{
    private InputController.ControlScheme currentScheme;
    private CinemachineCamera activeCamera;
        
    [Header("Input Gains")]
    [SerializeField] private float lookOrbitXMouse = 10f;
    [SerializeField] private float lookOrbitXController = 40f;
    [SerializeField] private float lookOrbitYMouse = -10f;
    [SerializeField] private float lookOrbitYController = 36f;
    [SerializeField] private float orbitScaleMouse = 5f;
    [SerializeField] private float orbitScaleController = 1f;

    private CinemachineInputAxisController axisController;
    
    private void OnEnable()
    {

        CameraManager.NewActiveCamera += CameraChanged;

        InputController.OnInputSchemeChanged += UpdateControls;

    }

    private void OnDisable()
    {
        
        InputController.OnInputSchemeChanged -= UpdateControls;
        CameraManager.NewActiveCamera -= CameraChanged;

    }

    private void CameraChanged() => UpdateControls(currentScheme);

    private void UpdateControls(InputController.ControlScheme controlScheme)
    {
        currentScheme = controlScheme;
        activeCamera = GetComponent<CinemachineBrain>().ActiveVirtualCamera as CinemachineCamera;
        if (activeCamera == null) return;

        if (!activeCamera.gameObject.TryGetComponent<CinemachineInputAxisController>(out var cam))
            return;

        axisController = cam;
        
        currentScheme = controlScheme;
        if (controlScheme == InputController.ControlScheme.Gamepad)
        {
            foreach (var controller in axisController.Controllers)
            {
                Debug.Log(controller.Name);

                switch (controller.Name)
                {
                    case "Look Orbit X":
                        controller.Input.Gain = lookOrbitXController;
                        break;
                    case "Look Orbit Y":
                        controller.Input.Gain = lookOrbitYController;
                        break;
                    case "Orbit Scale":
                        controller.Input.Gain = orbitScaleController;
                        break;
                    default:
                        break;
                }
                
            }
        }
        else
        {
            
            foreach (var controller in axisController.Controllers)
            {
                
                switch (controller.Name)
                {
                    case "Look Orbit X":
                        controller.Input.Gain = lookOrbitXMouse;
                        break;
                    case "Look Orbit Y":
                        controller.Input.Gain = lookOrbitYMouse;
                        break;
                    case "Orbit Scale":
                        controller.Input.Gain = orbitScaleMouse;
                        break;
                    default:
                        break;
                }
                
            }
            
        }
        
    }
    
    public void SetMouseSensitivity(float x, float y, float scale)
    {
        lookOrbitXMouse = x;
        lookOrbitYMouse = -y;
        orbitScaleMouse = scale;
        UpdateControls(InputController.CurrentControlScheme);
    }

    public void SetControllerSensitivity(float x, float y, float scale)
    {
        lookOrbitXController = x * 2;
        lookOrbitYController = y;
        orbitScaleController = scale;
        UpdateControls(InputController.CurrentControlScheme);

    }
}

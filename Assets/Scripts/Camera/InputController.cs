/* Summary
 * Detects the input scheme the user is currently using
 * https://discussions.unity.com/t/detect-when-device-changes-and-get-corresponding-control-scheme/905624/3
 */

using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Users;

[RequireComponent(typeof(CinemachineInputAxisController))]
public class InputController : MonoBehaviour
{

    public static InputController Instance;

    // Subscribe to this event
    public static event Action<ControlScheme> OnInputSchemeChanged;
    public static ControlScheme CurrentControlScheme { get; private set; }
    [SerializeField] private InputActionAsset inputActions;

    public InputUser user;
    private void Start() => StartAutoControlSchemeSwitching();
    private void OnDestroy() => StopAutoControlSchemeSwitching();
    
    void StartAutoControlSchemeSwitching()
    {
        Instance = this;
        user = InputUser.CreateUserWithoutPairedDevices();
        user.AssociateActionsWithUser(inputActions.actionMaps[0]); // need to be there at least one actionmap defined in InputActionAsset, otherwise rises exception during paring process
        ++InputUser.listenForUnpairedDeviceActivity;
        InputUser.onUnpairedDeviceUsed += InputUser_onUnpairedDeviceUsed;
        user.UnpairDevices();
    }
    private void StopAutoControlSchemeSwitching()
    {
        InputUser.onUnpairedDeviceUsed -= InputUser_onUnpairedDeviceUsed;       
        if (InputUser.listenForUnpairedDeviceActivity>0)
                --InputUser.listenForUnpairedDeviceActivity;       
        user.UnpairDevicesAndRemoveUser();
    }   

    private void InputUser_onUnpairedDeviceUsed(InputControl ctrl, UnityEngine.InputSystem.LowLevel.InputEventPtr eventPtr)
    {
        var device = ctrl.device;

        if ((CurrentControlScheme == ControlScheme.KeyboardMouse) &&
             ((device is Pointer) || (device is Keyboard)))
        {
            InputUser.PerformPairingWithDevice(device, user);
            if (OnInputSchemeChanged != null) OnInputSchemeChanged(ControlScheme.KeyboardMouse);
            SetUserControlScheme(ControlScheme.KeyboardMouse);
            return;
        }

        if (device is Gamepad)
        {
            if (OnInputSchemeChanged != null) OnInputSchemeChanged(ControlScheme.Gamepad);
            CurrentControlScheme = ControlScheme.Gamepad;
            SetUserControlScheme(ControlScheme.Gamepad);
        }
        else if ((device is Keyboard) || (device is Pointer))
        {
            if (OnInputSchemeChanged != null) OnInputSchemeChanged(ControlScheme.KeyboardMouse);
            CurrentControlScheme = ControlScheme.KeyboardMouse;
            SetUserControlScheme(ControlScheme.KeyboardMouse);
        }
        else return;

        user.UnpairDevices();
        InputUser.PerformPairingWithDevice(device, user);
    }
    public void SetUserControlScheme(ControlScheme scheme)
    {
        //user.ActivateControlScheme(scheme.ToString());
        user.ActivateControlScheme(inputActions.controlSchemes[(int)scheme]); // this should be faster and not vulnerable to scheme string names
    }
    public enum ControlScheme
    {
        KeyboardMouse = 0, Gamepad = 1 // just need to be same indexes as defined in inputActionAsset
    }

}
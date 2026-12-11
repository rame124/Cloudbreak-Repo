using System;
using UnityEngine;

public class InputStateTracker : MonoBehaviour
{

    public static InputStateTracker Instance;
    
    public bool usingController { get; private set; }

    private InputController.ControlScheme currentScheme;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        InputController.OnInputSchemeChanged += ControlSwap;
    }

    private void OnDisable()
    {
        InputController.OnInputSchemeChanged -= ControlSwap;
    }

    private void ControlSwap(InputController.ControlScheme controlScheme)
    {

        currentScheme = controlScheme;
        if (controlScheme == InputController.ControlScheme.Gamepad)
            usingController = true;
        else
            usingController = false;

    }
}

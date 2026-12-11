using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class VFX_Caller : MonoBehaviour
{
    
    private InputAction fireAction;
    [SerializeField] private VisualEffect dragonFire;

    private void OnEnable()
    {
        fireAction = InputSystem.actions?.FindAction("Fire");

        if (fireAction != null)
            fireAction.performed += playVFX;
    }

    private void OnDisable()
    {
        fireAction = InputSystem.actions?.FindAction("Fire");

        if (fireAction != null)
            fireAction.performed -= playVFX;
    }

    void playVFX(InputAction.CallbackContext context)
    {
        dragonFire.Play();
    }

    
}

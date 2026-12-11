using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class DragonAbilityUseCheck : MonoBehaviour
{

    public UnityEvent fireSupportUsed;

    private bool abilityCalled;
    
    private void Update()
    {
        if (DragonManager.Instance.State == DragonManager.DragonState.FireSupport ||
            DragonManager.Instance.State == DragonManager.DragonState.WingSupport)
        {
            abilityCalled = true;
        }
        else if (DragonManager.Instance.State == DragonManager.DragonState.None && abilityCalled)
        {
            fireSupportUsed.Invoke();
        }
        
        
    }
}

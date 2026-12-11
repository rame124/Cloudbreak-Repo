using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class TutorialFlightMonitor : MonoBehaviour
{
    public UnityEvent dragonRidden;
    private bool ridden;
    public UnityEvent dragonFlying;

    private void Update()
    {
        if (DragonManager.Instance.State == DragonManager.DragonState.Mounted)
        {
            if (!ridden)
            {
                dragonRidden.Invoke();
                ridden = true;
            }
            
            if(ridden && InputSystem.actions["Jump"].IsInProgress())
                dragonFlying.Invoke();
        }

    }
    
}

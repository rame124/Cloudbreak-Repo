using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class TutorialDamageCheck : MonoBehaviour
{
    bool playerInArea;
    private InputAction attackAction;

    public UnityEvent damaged;

    private float damagedTime;
    private float recencyTimer;
    
    private void OnEnable()
    {
        attackAction = InputSystem.actions["Attack"];

        attackAction.performed += Attacked;
    }

    private void OnDisable()
    {
        attackAction.performed -= Attacked;
    }

    private bool RecentlyTookDamage()
    {

        if (Time.time <= damagedTime + recencyTimer)
            return true;

        return false;

    }
    

    private void HealthOnOnHealthChanged(float arg1, float arg2)
    {
        damagedTime = Time.time;
    }

    private void Attacked(InputAction.CallbackContext obj)
    {
        if(playerInArea)
            damaged.Invoke();

    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInArea = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInArea = false;
    }
}

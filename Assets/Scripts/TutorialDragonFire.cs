using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class TutorialDragonFire : MonoBehaviour
{
    
    private HealthSystem health;
    private InputAction dragonFire;
    private bool firePerformed;
    
    public UnityEvent fireDamageDealt;
    
    private void Start()
    {
        health = this.GetComponent<HealthSystem>();
    }

    private void OnEnable()
    {
        dragonFire = InputSystem.actions["Fire Breathing"];

        dragonFire.performed += FirePerformed;
    }

    private void OnDisable()
    {
        dragonFire.performed -= FirePerformed;
    }

    private void FirePerformed(InputAction.CallbackContext obj)
    {
        firePerformed = !firePerformed;
    }

    private void Update()
    {
        if(firePerformed && health.CurrentHealth < health.MaxHealth)
            fireDamageDealt.Invoke();
    }
}

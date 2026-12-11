/* Summary
This script handles the input of actions to control animations
for attacking.
Authored by Britt Boughan 10/15/2026
*/

using System;
using System.Threading;
using KinematicCharacterController;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class DragonCombat : MonoBehaviour
{
    // re-enable this once we have a dragon animator setup
    [SerializeField] private Animator dragonAnimator;

    [Header("Attacks")]
    [Tooltip("Add the weapons or attacks the dragon will use in the order - i.e. primary attack, secondary attack, breath weapon")]
    [SerializeField] private Damage[] attack;
    [SerializeField] private float[] attackDamage;
    [SerializeField] private VisualEffect fireVFX;
    private Damage currentAttack;
    private float currentDamage;
    
    private InputAction primaryAttack;
    private InputAction secondaryAttack;
    private InputAction fireBreathing;
    private InputAction targetEnemies;

    private int primaryAttackAnimHash;
    private int secondaryAttackAnimHash;
    //private int fireBreathingAnimHash;

    public static Action<bool> EnemiesTargeted;
    private bool targetLocked;
    
    //private bool combatStarted;
    private bool animating;
    private bool isTargeting;

    [Header("Attack Stats")]
    [SerializeField] private float attackCooldown;
    [SerializeField] private float secondaryAttackCooldown;
    [SerializeField] private float fireBreathingCooldown;
    private float lastAttackTime = 0;
    private float lastBreathUseTime = 0;
    
    [Header("Stamina")]
    [SerializeField] private float combatStamina;
    [SerializeField] private float staminaRecoveryRate;
    [SerializeField] private float attackStaminaCost;
    [SerializeField] private float secondAtStaminaCost;
    [SerializeField] private float breatheStaminaCost;

    private float lastCombatActionTime = Mathf.Infinity;

    [SerializeField, Space(10f)] private TargetGroup combatTarget;

    [Header("VFX")]
    [SerializeField] private VisualEffect melee;
    
    private CombatStaminaManager staminaManager;
    
    public float StaminaRecoveryRate() => staminaRecoveryRate;
    public float MaxStamina() => combatStamina;
    
    private void OnEnable()
    {
        primaryAttack = InputSystem.actions["Attack"];
        secondaryAttack = InputSystem.actions["Secondary Attack"];
        fireBreathing = InputSystem.actions["Fire Breathing"];
        targetEnemies = InputSystem.actions["Target"];
        
        primaryAttack.performed += PrimaryAttack;
        secondaryAttack.performed += SecondaryAttack;
        fireBreathing.performed += FireBreathing;
        targetEnemies.performed += StartTargeting;
        targetEnemies.canceled += FinishTargeting;
        
        //CombatStarted += Combat;
        TargetGroup.OutofEnemies += NoEnemies;
        

    }

    private void OnDisable()
    {
        primaryAttack.performed -= PrimaryAttack;
        secondaryAttack.performed -= SecondaryAttack;
        fireBreathing.performed -= FireBreathing;
        targetEnemies.performed -= StartTargeting;
        targetEnemies.canceled -= FinishTargeting;
        
        //CombatStarted -= Combat;
        TargetGroup.OutofEnemies -= NoEnemies;

        isTargeting = false;

        combatTarget.ShowTargetingSphere(false);
        SetTargetLock(false);
    }

    private void Start()
    {
        //re-enable these once the animator has animations to call
        primaryAttackAnimHash = Animator.StringToHash("Attack");
        secondaryAttackAnimHash = Animator.StringToHash("FlySwipe");
        //fireBreathingAnimHash = Animator.StringToHash("FireBreath");
        

        //InvokeRepeating(nameof(Timer), .01f, 1);
        staminaManager = CombatStaminaManager.instance;

    }

    private void Timer()
    {
        if (float.IsPositiveInfinity(lastCombatActionTime)) return;
        
        Debug.Log(Time.time - lastCombatActionTime + " time since last combat action");
        
    }

    private void NoEnemies()
    {

        //CombatStarted.Invoke();
        lastCombatActionTime = Mathf.Infinity;
        SetTargetLock(false);

    }
    
    private void LateUpdate()
    {

        if (DragonManager.Instance == null || !DragonManager.Instance.IsMounted)
        {
            if(isTargeting)
            {
                isTargeting = false;
                combatTarget.ShowTargetingSphere(false);
            }

            if (targetLocked)
                SetTargetLock(false);
            
            return;
        }
        
        
        if(isTargeting)
            combatTarget.UpdateTargetingPosition();
        
    }
    
    private void StartTargeting(InputAction.CallbackContext callbackContext)
    {

        if (DragonManager.Instance == null || !DragonManager.Instance.IsMounted) return;
        
        isTargeting = true;
        combatTarget.ShowTargetingSphere(true);


    }

    private void FinishTargeting(InputAction.CallbackContext callbackContext)
    {
        if (!isTargeting)
            return;

        isTargeting = false;
        combatTarget.ShowTargetingSphere(false);
        
        if (DragonManager.Instance == null || !DragonManager.Instance.IsMounted) return;

        if (combatTarget.TryLockTargets())
            SetTargetLock(true);


    }

    public void SetTargetLock(bool state)
    {
        if(!state)
            combatTarget.ClearTargets();

        if (targetLocked == state)
            return;

        targetLocked = state;
        
        EnemiesTargeted?.Invoke(state);
    }

    private void FireBreathing(InputAction.CallbackContext obj)
    {
        if (DragonManager.Instance == null || !DragonManager.Instance.IsMounted) return;

        if (Time.time < lastBreathUseTime + fireBreathingCooldown)
            return;

        if (!animating)
        {
            if (!staminaManager.TryUseStamina(breatheStaminaCost))
            {
                Debug.Log("Out of stamina!");
                return;
            }
            
            dragonAnimator.Play("FireBreath");
            fireVFX.Play();
            //StartAttack();
        }
        else
            return;
        
        
        
        lastBreathUseTime = Time.time;
        lastCombatActionTime = Time.time;
        
        Debug.Log("Fire Breathing Attack");
        
        currentAttack = attack[2];
        currentDamage = attackDamage[2];

        
        // ANIMATION (FIRE BREATH): Existing placeholder for mounted fire breath.
    }

    private void SecondaryAttack(InputAction.CallbackContext obj)
    {
        // The unused secondary input now breaks a turret harpoon.
        if (DragonManager.Instance != null && DragonManager.Instance.IsMounted)
        {
            DragonMovement movement = GetComponentInParent<DragonMovement>();
            if (movement == null) movement = GetComponentInChildren<DragonMovement>();
            if (movement != null) movement.BreakHarpoon();
        }
        
        /*if (DragonManager.Instance == null || !DragonManager.Instance.IsMounted) return;
        
        if (Time.time < lastAttackTime + secondaryAttackCooldown)
            return;

        if (currentStamina < 0)
        {
            Debug.Log("Out of stamina!");
            return;
        }
        
        lastAttackTime = Time.time;
        lastCombatActionTime = Time.time;
        
        Debug.Log("Secondary Attack");
        
        currentAttack = attack[1];
        currentDamage = attackDamage[1];
        
        // ANIMATION (ATTACK): Existing placeholder for the mounted secondary attack.
        

        currentStamina -= secondAtStaminaCost;
        
        if(!animating)
            dragonAnimator.Play(secondaryAttackAnimHash);*/

    }

    private void PrimaryAttack(InputAction.CallbackContext obj)
    {
        if (DragonManager.Instance == null || !DragonManager.Instance.IsMounted) return;
        
        if (Time.time < lastAttackTime + attackCooldown)
            return;

        if (!animating)
        {
            if (!staminaManager.TryUseStamina(attackStaminaCost))
            {
                Debug.Log("Out of stamina!");
                return;
            }

            dragonAnimator.Play(DragonManager.Instance.Movement.IsFlying
                ? secondaryAttackAnimHash
                : primaryAttackAnimHash);
        }
        else
            return;
        

        
        lastAttackTime = Time.time;
        lastCombatActionTime = Time.time;
        
        Debug.Log("Primary Attack");

        currentAttack = attack[0];
        currentDamage = attackDamage[0];

        // ANIMATION (ATTACK): Existing placeholder for the mounted primary attack.


    }

    // ANIMATION EVENT: Enable the selected attack hitbox at the impact/release frame.
    public void StartAttack()
    {
        if (currentAttack != null)
            currentAttack.StartAttack(currentDamage);
        
    }

    // ANIMATION EVENT: Disable attack hitboxes when the damaging frames finish.
    public void FinishAttack()
    {

        foreach (Damage dmg in attack)
            dmg.StopAttack();
        
    }

    public void AnimationLock(bool apply) => animating = apply;


    

}

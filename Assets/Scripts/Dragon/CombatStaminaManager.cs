using System;
using KinematicCharacterController;
using UnityEngine;

/// <summary>
/// For use to track stamina recovery after combat - i.e. when the dragon is disabled
/// </summary>
public class CombatStaminaManager : MonoBehaviour
{

    public static CombatStaminaManager instance;
    
    [SerializeField] private DragonCombat dragonCombat;

    [ReadOnly][SerializeField] private float currentStamina;
    private float staminaRecoveryRate;
    private float combatStamina;
    
    [SerializeField] private float staminaRecoveryDelay;
    public float MaxStamina() => combatStamina;

    private void Awake()
    {
        instance = this;

        staminaRecoveryRate = dragonCombat.StaminaRecoveryRate();
        combatStamina = dragonCombat.MaxStamina();
        currentStamina = combatStamina;
        
    }
    
    private void Update()
    {
        
        if(DragonManager.Instance == null)
            return;

        // returns if we're at max stamina.
        if (Mathf.Approximately(currentStamina, combatStamina))
            return;

        // if not in combat, recover stamina equal to the recovery rate every second
        // if in combat, update current stamina
        if (DragonManager.Instance.State == DragonManager.DragonState.None)
            currentStamina = Mathf.Clamp(
                currentStamina + staminaRecoveryRate * Time.deltaTime, 0, combatStamina);

    }

    // for use by HUD to report dragon's stamina value
    public float Stamina() => currentStamina;

    public bool TryUseStamina(float amount)
    {

        if (currentStamina <= 0f || amount < 0f)
            return false;

        currentStamina = Mathf.Max(0f, currentStamina - amount);
        return true;

    }

}

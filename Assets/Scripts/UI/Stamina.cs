using UnityEngine;
using UnityEngine.UI;

public class Stamina : MonoBehaviour
{
    [Header("Stamina")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float regenRate = 20f;

    [Header("Dash")]
    public float dashCost = 25f;

    [Header("UI")]
    public Slider staminaBar;

    private void Start()
    {
        currentStamina = maxStamina;

        staminaBar.maxValue = maxStamina;
        staminaBar.value = currentStamina;
    }

    private void Update()
    {
        // Regenerate stamina
        currentStamina += regenRate * Time.deltaTime;
        currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);

        staminaBar.value = currentStamina;
    }

    public bool TryUseDash()
    {
        if (currentStamina < dashCost)
            return false;

        currentStamina -= dashCost;
        staminaBar.value = currentStamina;

        return true;
    }
}
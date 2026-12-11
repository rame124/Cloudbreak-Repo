using UnityEngine;
using UnityEngine.UI;

public class DragonStaminaUI : MonoBehaviour
{
    [SerializeField] private Slider slider;

    private void Update()
    {
        if (CombatStaminaManager.instance == null)
            return;

        slider.maxValue = CombatStaminaManager.instance.MaxStamina();
        slider.value = CombatStaminaManager.instance.Stamina();
    }
}
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ManaBar : MonoBehaviour
{
    [SerializeField] private ManaSystem targetMana;
    [SerializeField] private Slider manaSlider;
    [SerializeField] private Image manaFill;
    [SerializeField] private TMP_Text manaText;

    private void LateUpdate()
    {
        if (targetMana == null) return;
        float current = targetMana.CurrentMana;
        float maximum = targetMana.MaxMana;
        if (manaSlider != null)
        {
            manaSlider.maxValue = maximum;
            manaSlider.SetValueWithoutNotify(current);
        }
        if (manaFill != null)
            manaFill.fillAmount = maximum > 0f ? current / maximum : 0f;
        if (manaText != null)
            manaText.text = Mathf.FloorToInt(current) + " / " + Mathf.FloorToInt(maximum);
    }
}
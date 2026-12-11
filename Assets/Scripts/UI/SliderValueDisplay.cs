using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SliderValueDisplay : MonoBehaviour
{
    public Slider slider;
    public TMP_Text valueText;

    private void Start()
    {
        UpdateValue(slider.value);

        slider.onValueChanged.AddListener(UpdateValue);
    }

    private void UpdateValue(float value)
    {
        valueText.text = value.ToString("F1");
    }

    private void OnDestroy()
    {
        slider.onValueChanged.RemoveListener(UpdateValue);
    }
}
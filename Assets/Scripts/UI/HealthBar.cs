
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class HealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HealthSystem targetHealth;
    [SerializeField] private RectTransform fillRect;
    [SerializeField] private TMP_Text healthText;

    private Vector3 originalScale;

    private void Awake()
    {
        if (fillRect != null)
            originalScale = fillRect.localScale;

        if (targetHealth == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                targetHealth = player.GetComponent<HealthSystem>();
        }
    }

    private void OnEnable()
    {
        if (targetHealth != null)
        {
            targetHealth.OnHealthChanged += UpdateHealthBar;
            targetHealth.OnDeath += ShowDeathScreen;

            UpdateHealthBar(
                targetHealth.CurrentHealth,
                targetHealth.MaxHealth
            );
        }
    }

    private void OnDisable()
    {
        if (targetHealth != null)
        {
            targetHealth.OnHealthChanged -= UpdateHealthBar;
            targetHealth.OnDeath -= ShowDeathScreen;
        }
    }

    private void UpdateHealthBar(float current, float maximum)
    {
        float percent = maximum > 0f ? current / maximum : 0f;

        if (fillRect != null)
        {
            fillRect.localScale = new Vector3(
                originalScale.x * percent,
                originalScale.y,
                originalScale.z
            );
        }

        if (healthText != null)
        {
            healthText.text = Mathf.CeilToInt(current).ToString();/* + " / " +
            Mathf.CeilToInt(maximum)*/;
        }
    }

    private void ShowDeathScreen()
    {
        SceneManager.LoadScene("GAMEOVER");
    }
}

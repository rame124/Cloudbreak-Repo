using System;
using UnityEngine;

[RequireComponent(typeof(HealthSystem))]
public class ManaSystem : MonoBehaviour
{
    [Header("Mana")]
    [SerializeField] private float maxMana = 50f;
    [SerializeField] private float regenerationDelay = 5f;
    [SerializeField] private float regenerationRate = 5f;

    private float mana;
    private float lastHitTime = float.NegativeInfinity;
    private HealthSystem health;

    public float MaxMana => maxMana;
    public float CurrentMana => mana;
    public event Action<float, float> OnManaChanged;

    private void Awake()
    {
        health = GetComponent<HealthSystem>();
        maxMana = Mathf.Max(1f, maxMana);
        mana = maxMana;
    }

    private void Start()
    {
        OnManaChanged?.Invoke(mana, maxMana);
    }

    private void Update()
    {
        if (health.IsDead || mana >= maxMana ||
            Time.time - lastHitTime < regenerationDelay)
            return;

        // Only regenerate after enough time without a hit.
        float previous = mana;
        mana = Mathf.Min(maxMana, mana + Mathf.Max(0f, regenerationRate) * Time.deltaTime);
        if (mana != previous)
            OnManaChanged?.Invoke(mana, maxMana);
    }

    public void NotifyHit()
    {
        lastHitTime = Time.time;
    }

    public bool HasMana(float cost)
    {
        return cost >= 0f && mana >= cost;
    }

    public bool TrySpendMana(float cost)
    {
        if (!isActiveAndEnabled || health.IsDead || Time.timeScale <= 0f || !HasMana(cost))
            return false;

        mana -= cost;
        OnManaChanged?.Invoke(mana, maxMana);
        return true;
    }
}
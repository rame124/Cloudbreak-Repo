
using System;
using System.Collections;
using KinematicCharacterController;
using UnityEngine;
using UnityEngine.VFX;

public class HealthSystem : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [ReadOnly] [SerializeField] private float currentHealth;
    [SerializeField] private float enemyDestroyDelay = 1f;
    [SerializeField] private Animator animator;
    
    private string hitRenderPropertyName = "_flashAmount";
    private float hitShaderAmount = 1f;
    [SerializeField] private Material objectMaterial;
    private float hitHighlightFadeDuration = .1f;
    private Coroutine highlightCoroutine;
    
    private float health;

    [Header("Health Regeneration")]
    [SerializeField] private bool regenerateHealth = false;
    [SerializeField] private float healthRegenRate = 1f;
    [SerializeField] private float healthRegenDelay = 5f;

    private float lastHitTime = float.NegativeInfinity;

    [Header("Specialized Stats")]
    [Tooltip("Use this to reduce the amount of incoming damage by a percentage.")]
    [SerializeField][Range(0,1)] private float damageReduction;
    private float regenTimer;
    
    [Header("FireDamage")]
    [SerializeField] private VisualEffect fireVFX;
    private bool fireDamageTaken;

    [Header("Blood VFX")]
    [SerializeField] private VisualEffect bloodVFX;

    public float MaxHealth => maxHealth;
    private float baseDamageReduction;
    public float CurrentHealth => health;
    public bool IsDead { get; private set; }

    // The UI listens to this whenever health changes.
    public event Action<float, float> OnHealthChanged;
    public event Action OnDeath;

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        health = maxHealth;

        baseDamageReduction = damageReduction;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (objectMaterial == null)
        {
            objectMaterial = GetComponentInChildren<Renderer>()?.sharedMaterial;
        }
        
        
    }
    public event Action Hit;

    private void Start()
    {
        OnHealthChanged?.Invoke(health, maxHealth);
    }

    private void Update()
    {
        // Do not heal if regeneration is disabled,
        // the character is dead, or health is full.
        if (!regenerateHealth || IsDead || health >= maxHealth ||
            Time.time - lastHitTime < healthRegenDelay)
        {
            regenTimer = 0f;
            return;
        }

        // Keep track of how much time has passed.
        regenTimer += Time.deltaTime;

        // Heal once every second when outside of combat.
        if (regenTimer >= 1f)
        {
            regenTimer = 0f;

            if (!IsInCombat())
                Heal(healthRegenRate);
        }
    }

    private bool IsInCombat()
    {
        // Check if regular enemies are fighting the player.
        EnemyAI[] enemies = FindObjectsByType<EnemyAI>(
            FindObjectsSortMode.None);

        foreach (EnemyAI enemy in enemies)
        {
            if (!enemy.isActiveAndEnabled)
                continue;

            EnemyBlackboard board = enemy.GetComponent<EnemyBlackboard>();

            if (board != null && board.target != null &&
                (board.targetInRange || enemy.IsCommittedToAttack))
            {
                return true;
            }
        }

        // Check the scripted boss.
        ScriptedBoss boss = FindFirstObjectByType<ScriptedBoss>();

        if (boss != null && boss.isActiveAndEnabled)
            return true;

        // Check the golem.
        GolemController golem = FindFirstObjectByType<GolemController>();

        if (golem != null && golem.isActiveAndEnabled &&
            golem.IsPlayerVisible())
        {
            HealthSystem golemHealth = golem.GetComponent<HealthSystem>();

            if (golemHealth != null && !golemHealth.IsDead)
                return true;
        }

        return false;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        // Reset health regeneration when damage is taken.
        lastHitTime = Time.time;
        regenTimer = 0f;

        //float reductionAmount = amount * damageReduction;

        //health = Mathf.Max(0f, health - (amount - reductionAmount));
        //health = Mathf.Max(0f, health - amount);

        // Apply defence buff before removing health.
        // Example: 40 damage with 50% reduction = 20 damage.
        float finalDamage = amount * (1f - damageReduction);

        // Reset player mana regeneration without changing
        // the existing Hit event.
        GetComponent<ManaSystem>()?.NotifyHit();

        health = Mathf.Max(0f, health - finalDamage);

        Debug.Log(name + " took " + finalDamage +
                  " damage. Health: " + health + "/" + maxHealth);

        OnHealthChanged?.Invoke(health, maxHealth);

        if (objectMaterial != null)
        {
            if (highlightCoroutine != null)
            {
                StopCoroutine(highlightCoroutine);
            }

            highlightCoroutine = StartCoroutine(FadeHitHighlight());
        }

        if (health <= 0f)
        {
            Die();
        }
        else if (animator != null && HasTrigger("Hit"))
        {
            animator.SetTrigger("Hit");
        }
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        health = Mathf.Min(maxHealth, health + amount);

        OnHealthChanged?.Invoke(health, maxHealth);
    }

    public void SetDamageReduction(float amount)
    {
        
        if(amount == damageReduction)
            return;

        damageReduction = Mathf.Clamp01(amount);

    }

    private bool HasTrigger(string triggerName)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == triggerName &&
                parameter.type == AnimatorControllerParameterType.Trigger)
            {
                return true;
            }
        }

        return false;
    }

    public void ResetDamageReduction() => damageReduction = baseDamageReduction;

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;

        if (fireDamageTaken)
        {
            if (fireVFX != null)
                fireVFX.Play();
        }

        // Remove any active damage reduction.
        damageReduction = 0f;

        EnemyAI ai = GetComponent<EnemyAI>();
        if (ai != null)
            ai.enabled = false;

        EnemyMovement enemyMovement = GetComponent<EnemyMovement>();
        if (enemyMovement != null)
            enemyMovement.StopMovement();

        CharacterMovement playerMovement =
            GetComponent<CharacterMovement>();

        if (playerMovement != null)
            playerMovement.SetCanMove(false);

        PlayerAttack playerAttack = GetComponent<PlayerAttack>();
        if (playerAttack != null)
            playerAttack.enabled = false;

        EnemyCombat enemyCombat = GetComponent<EnemyCombat>();
        if (enemyCombat != null)
            enemyCombat.enabled = false;

        foreach (Damage weapon in GetComponentsInChildren<Damage>())
        {
            weapon.StopAttack();
        }

        if (animator != null)
        {
            if (HasTrigger("Hit"))
                animator.ResetTrigger("Hit");

            if (HasTrigger("Attack"))
                animator.ResetTrigger("Attack");

            if (HasTrigger("Die"))
                animator.SetTrigger("Die");
        }

        OnDeath?.Invoke();

        // Keep the player in the scene.
        // Only enemies are destroyed.
        if (CompareTag("Enemy"))
            StartCoroutine(DestroyAfterDeath());
    }

    public void TakeDamage(float amount, bool bypassReduction, bool isFire)
    {
        if (IsDead || amount <= 0f)
            return;
            

        // Reset health regeneration when damage is taken.
        lastHitTime = Time.time;
        regenTimer = 0f;

        fireDamageTaken = isFire;

        if (!bypassReduction)
        {
            TakeDamage(amount);
            bloodVFX.Play();
            return;
        }

        GetComponent<ManaSystem>()?.NotifyHit();
        Hit?.Invoke();

        health = Mathf.Max(0f, health - amount);

        Debug.Log(name + " health: " + health + "/" + maxHealth);

        OnHealthChanged?.Invoke(health, maxHealth);

        if (objectMaterial != null)
        {
            if (highlightCoroutine != null)
            {
                StopCoroutine(highlightCoroutine);
            }

            highlightCoroutine = StartCoroutine(FadeHitHighlight());
        }

        if (health <= 0f)
        {
            Die();
        }
        else if (animator != null && HasTrigger("Hit"))
        {
            animator.SetTrigger("Hit");
        }
    }

    private IEnumerator FadeHitHighlight()
    {
        if (objectMaterial == null) yield break;
        float hitTime = 0f;
        objectMaterial.SetFloat(hitRenderPropertyName, hitShaderAmount);

        while (hitTime < hitHighlightFadeDuration)
        {
            hitTime += Time.deltaTime;
            float currentHighlight = Mathf.Lerp(hitShaderAmount, 0f, hitTime / hitHighlightFadeDuration);
            objectMaterial.SetFloat(hitRenderPropertyName, currentHighlight);
            yield return null;
        }
        
        objectMaterial.SetFloat(hitRenderPropertyName, 0f);
        highlightCoroutine = null;


    }

    private IEnumerator DestroyAfterDeath()
    {
        if (animator != null && HasTrigger("Die"))
        {
            float timeout = 2f;

            // Wait for the death animation to start.
            while (timeout > 0f &&
                   !animator.GetCurrentAnimatorStateInfo(0).IsName("Dead_1"))
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            // Wait for the death animation to finish.
            if (animator.GetCurrentAnimatorStateInfo(0).IsName("Dead_1"))
            {
                while (animator != null &&
                       animator.GetCurrentAnimatorStateInfo(0).IsName("Dead_1") &&
                       animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
                {
                    yield return null;
                }
            }
            else
            {
                Debug.LogWarning(name + " did not enter Dead_1 animation.");
            }
        }

        yield return new WaitForSeconds(enemyDestroyDelay);

        Destroy(gameObject);
    }

    private void LateUpdate()
    {
        currentHealth = CurrentHealth;
    }
}


using System.Collections;
using UnityEngine;

public class EnemyCombat : MonoBehaviour
{
    [Header("Weapon")]
    [SerializeField] private Damage weapon;
    [SerializeField] private float attackDamage = 5f;
    [SerializeField] private Animator anim;

    [Header("Attack Timing")]
    [SerializeField] private bool useAnimationEvents = false;
    [SerializeField] private float hitStartTime = 0.15f;
    [SerializeField] private float hitDuration = 0.2f;

    private HealthSystem health;
    private Coroutine routine;
    private bool dragonAttack;

    private void Awake()
    {
        health = GetComponent<HealthSystem>();

        if (anim == null)
            anim = GetComponentInChildren<Animator>();
    }

    public void PerformAttack()
    {
        BeginAttack(null, false);
    }

    public void PerformDragonAttack(HealthSystem target)
    {
        if (target == null)
        {
            Debug.LogWarning(name + ": Dragon HealthSystem not found.");
            return;
        }
        if (target.IsDead) return;
        BeginAttack(target, true);
    }

    private void BeginAttack(HealthSystem target, bool attackingDragon)
    {
        // Don't attack if the enemy is dead or has no weapon.
        if ((!attackingDragon && weapon == null) || (health != null && health.IsDead))
            return;

        // Stop any previous attack.
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (weapon != null) weapon.StopAttack();
        dragonAttack = attackingDragon;

        // Randomly choose one of the three attack animations.
        if (anim != null)
        {
            // Randomly select 0, 1, or 2.
            int attackType = Random.Range(0, 3);

            // Tell the Animator which attack to play.
            anim.SetInteger("AttackType", attackType);

            // Trigger the selected attack animation.
            anim.SetTrigger("Attack");
        }

        // AI already checked the distance to the dragon's body.
        if (dragonAttack)
        {
            float before = target.CurrentHealth;
            target.TakeDamage(attackDamage);
            Debug.Log(name + " attacked dragon " + target.name +
                      " | Requested damage: " + attackDamage +
                      " | Health: " + before + " -> " + target.CurrentHealth);
            if (before == target.CurrentHealth)
                Debug.LogWarning("Dragon health unchanged. Check attack damage and damage reduction.");
            return;
        }

        // Use automatic timing when animation events are disabled.
        if (!useAnimationEvents)
            routine = StartCoroutine(AttackTiming());
    }

    private IEnumerator AttackTiming()
    {
        yield return new WaitForSeconds(hitStartTime);

        StartWeaponDamage();

        yield return new WaitForSeconds(hitDuration);

        StopWeaponDamage();

        routine = null;
    }

    // Animation Event: sword begins swinging.
    public void StartWeaponDamage()
    {
        // Prevent animation events from dealing damage a second time.
        if (dragonAttack) return;
        if (weapon != null && (health == null || !health.IsDead))
        {
            weapon.StartAttack(attackDamage);

            Debug.Log(name + " weapon damage started.");
        }
    }

    // Animation Event: sword finishes swinging.
    public void StopWeaponDamage()
    {
        if (weapon != null)
        {
            weapon.StopAttack();
        }
    }

    // Optional alternate names for Animation Events.
    public void EnableWeaponCollider()
    {
        StartWeaponDamage();
    }

    public void DisableWeaponCollider()
    {
        StopWeaponDamage();
    }

    private void OnDisable()
    {
        if (routine != null)
            StopCoroutine(routine);

        routine = null;

        StopWeaponDamage();
    }
}

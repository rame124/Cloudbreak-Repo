
using System.Collections;
using System.Collections.Generic;
using KinematicCharacterController;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class PlayerAttack : MonoBehaviour
{
    [Header("Weapon")]
    [SerializeField] private Damage sword;
    [SerializeField] private float swordDamage = 25f;
    [SerializeField] private GameObject player;

    [Header("Combo Settings")]
    [Tooltip("Time between starting each attack.")]
    [SerializeField] private float cooldown = 0.7f;

    [Tooltip("How long the player can wait before the combo resets.")]
    [SerializeField] private float comboResetTime = 1.2f;

    [Tooltip("How early before the next attack a button press can be queued.")]
    [SerializeField] private float inputBufferTime = 0.3f;

    [Header("Enemy Snapping")]
    [SerializeField] private float snapToEnemyMaxRadius = 5f;
    [SerializeField] private float snapToEnemyMinRadius = 1.5f;
    [SerializeField] private float extraDistanceFromEnemy = 1.5f;
    [SerializeField] private float enemySnapCooldown = 1f;

    [Header("Animation")]
    [SerializeField] private Animator anim;

    [Tooltip("Enable when all attack animations have weapon events.")]
    [SerializeField] private bool useAnimationEvents = false;

    [SerializeField] private float hitStartTime = 0.15f;
    [SerializeField] private float hitDuration = 0.2f;

    [Header("VFX")]
    [SerializeField] private VisualEffect slash;
    [SerializeField] private VisualEffect slash2;
    [SerializeField] private VisualEffect slash3;

    private readonly Collider[] enemiesInSnapRange =
        new Collider[20];

    private InputAction attackingAction;
    private HealthSystem health;
    private KinematicCharacterMotor motor;

    private bool needSnap;
    private Transform lastAttackedEnemy;

    private Coroutine attackRoutine;
    private Coroutine snapRoutine;

    private int comboCount = 0;
    private float attackTimer = 0f;
    private float comboTimer = 0f;
    private float bufferedInputTimer = 0f;
    private bool attackBuffered = false;

    private void Awake()
    {
        if (player == null)
            player = gameObject;

        health = player.GetComponent<HealthSystem>();
        motor = player.GetComponent<KinematicCharacterMotor>();

        if (anim == null)
            anim = player.GetComponentInChildren<Animator>();

        needSnap = false;
    }

    private void OnEnable()
    {
        attackingAction = InputSystem.actions?.FindAction("Attack");

        needSnap = false;

        if (attackingAction != null)
            attackingAction.performed += PerformAttack;
    }

    private void OnDisable()
    {
        if (attackingAction != null)
            attackingAction.performed -= PerformAttack;

        if (attackRoutine != null)
            StopCoroutine(attackRoutine);

        if (snapRoutine != null)
            StopCoroutine(snapRoutine);

        attackRoutine = null;
        snapRoutine = null;

        DisableWeaponCollider();
        ResetCombo();
    }

    private void Update()
    {
        if (health != null && health.IsDead)
        {
            ResetCombo();
            return;
        }

        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;

        if (comboTimer > 0f)
        {
            comboTimer -= Time.deltaTime;

            if (comboTimer <= 0f)
                ResetCombo();
        }

        if (attackBuffered)
        {
            bufferedInputTimer -= Time.deltaTime;

            if (bufferedInputTimer <= 0f)
            {
                attackBuffered = false;
            }
            else if (attackTimer <= 0f)
            {
                attackBuffered = false;
                StartAttack();
            }
        }
    }

    private void PerformAttack(InputAction.CallbackContext context)
    {
        if (health != null && health.IsDead)
            return;

        if (sword == null)
            return;

        if (attackTimer <= 0f)
        {
            StartAttack();
        }
        else if (attackTimer <= inputBufferTime)
        {
            attackBuffered = true;
            bufferedInputTimer = inputBufferTime;
        }
    }

    private void StartAttack()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        DisableWeaponCollider();

        comboCount++;

        if (comboCount > 3)
            comboCount = 1;

        Debug.Log("Player Combo Attack: " + comboCount);

        attackTimer = cooldown;
        comboTimer = comboResetTime;

        SnapToEnemy();

        PlayAttackAnimation();

        // Only use the timer when animation events are disabled.
        if (!useAnimationEvents)
            attackRoutine = StartCoroutine(AttackTiming());
    }

    private void PlayAttackAnimation()
    {
        if (anim == null)
            return;

        string triggerName = "Attack" + comboCount;

        if (HasTrigger(triggerName))
        {
            anim.SetTrigger(triggerName);
            return;
        }

        if (HasTrigger("Attack1"))
        {
            anim.SetTrigger("Attack1");
        }
        else if (HasTrigger("Attack"))
        {
            anim.SetTrigger("Attack");
        }
    }

    private bool HasTrigger(string triggerName)
    {
        if (anim == null)
            return false;

        foreach (AnimatorControllerParameter parameter in anim.parameters)
        {
            if (parameter.name == triggerName &&
                parameter.type == AnimatorControllerParameterType.Trigger)
            {
                return true;
            }
        }

        return false;
    }

    private IEnumerator AttackTiming()
    {
        yield return new WaitForSeconds(hitStartTime);

        EnableWeaponCollider();

        yield return new WaitForSeconds(hitDuration);

        DisableWeaponCollider();

        attackRoutine = null;
    }

    private void SnapToEnemy()
    {
        HealthSystem target = LookForEnemySnap();

        if (target == null || motor == null)
            return;

        Vector3 direction =
            target.transform.position - player.transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        Vector3 destination =
            target.transform.position -
            direction * extraDistanceFromEnemy;

        destination.y = player.transform.position.y;

        if (needSnap)
        {
            motor.SetPositionAndRotation(
                destination,
                Quaternion.LookRotation(direction)
            );

            lastAttackedEnemy = target.transform;
        }
        else
        {
            Debug.Log("not snapping worked");
            motor.SetRotation(Quaternion.LookRotation(direction));
        }

        if (snapRoutine != null)
            StopCoroutine(snapRoutine);

        snapRoutine = StartCoroutine(
            ResetLastEnemy(target.transform)
        );
    }

    private HealthSystem LookForEnemySnap()
    {
        needSnap = false;

        int count = Physics.OverlapSphereNonAlloc(
            player.transform.position,
            snapToEnemyMaxRadius,
            enemiesInSnapRange,
            LayerMask.GetMask("enemy")
        );

        List<EnemyTargets> candidates =
            new List<EnemyTargets>();

        for (int i = 0; i < count; i++)
        {
            HealthSystem enemy =
                enemiesInSnapRange[i].GetComponentInParent<HealthSystem>();

            if (enemy == null ||
                enemy.IsDead ||
                !enemy.CompareTag("Enemy") ||
                enemy.transform == lastAttackedEnemy)
            {
                continue;
            }

            float distance = Vector3.Distance(
                player.transform.position,
                enemy.transform.position
            );

            if (distance < snapToEnemyMinRadius)
            {
                Vector3 start =
                    player.transform.position + Vector3.up;

                Vector3 end =
                    enemy.transform.position + Vector3.up;

                Vector3 direction = end - start;

                if (Physics.Raycast(
                    start,
                    direction.normalized,
                    out RaycastHit hit,
                    direction.magnitude + 0.5f))
                {
                    HealthSystem hitHealth =
                        hit.collider.GetComponentInParent<HealthSystem>();

                    if (hitHealth != null)
                    {
                        needSnap = false;
                        return hitHealth;
                    }
                }
            }

            candidates.Add(new EnemyTargets(enemy, distance));
        }

        candidates.Sort(
            (a, b) => a.score.CompareTo(b.score)
        );

        foreach (EnemyTargets candidate in candidates)
        {
            Vector3 start =
                player.transform.position + Vector3.up;

            Vector3 end =
                candidate.enemy.transform.position + Vector3.up;

            Vector3 direction = end - start;

            if (direction.sqrMagnitude < 0.001f)
                continue;

            if (Physics.Raycast(
                start,
                direction.normalized,
                out RaycastHit hit,
                direction.magnitude + 0.5f))
            {
                HealthSystem hitHealth =
                    hit.collider.GetComponentInParent<HealthSystem>();

                if (hitHealth == candidate.enemy)
                {
                    needSnap = true;
                    return candidate.enemy;
                }
            }
        }

        needSnap = false;
        return null;
    }

    private IEnumerator ResetLastEnemy(Transform target)
    {
        yield return new WaitForSeconds(enemySnapCooldown);

        if (lastAttackedEnemy == target)
            lastAttackedEnemy = null;

        snapRoutine = null;
    }

    private void ResetCombo()
    {
        comboCount = 0;
        comboTimer = 0f;

        attackBuffered = false;
        bufferedInputTimer = 0f;
    }

    // Called by animation events or attack timing.
    public void EnableWeaponCollider()
    {
        Debug.Log("PLAYER SWORD DAMAGE STARTED");

        if (sword != null &&
            (health == null || !health.IsDead))
        {
            sword.StartAttack(swordDamage);
        }
        else
        {
            Debug.LogWarning("Player sword missing or player dead");
        }
    }

    public void DisableWeaponCollider()
    {
        Debug.Log("PLAYER SWORD DAMAGE STOPPED");

        if (sword != null)
            sword.StopAttack();
    }

    // Optional animation event methods for slash effects.
    private void slashVFX1()
    {
        slash.Play();
    }

    private void slashVFX2()
    {
        if (slash2 != null)
            slash2.Play();
    }

    private void slashVFX3()
    {
        if (slash3 != null)
            slash3.Play();
    }

    private struct EnemyTargets
    {
        public HealthSystem enemy;
        public float score;

        public EnemyTargets(HealthSystem enemy, float score)
        {
            this.enemy = enemy;
            this.score = score;
        }
    }
}

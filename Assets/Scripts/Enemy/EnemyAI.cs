
using System;
using UnityEngine;
using KinematicCharacterController;
using Random = UnityEngine.Random;

public class EnemyAI : MonoBehaviour
{
    private enum EnemyState
    {
        Approach,
        Circle,
        Windup,
        Attack,
        Recovery
    }

    [Header("References")]
    [SerializeField] private EnemyBlackboard blackboard;
    [SerializeField] private EnemyMovement movement;
    [SerializeField] private EnemyCombatManager combatManager;
    [SerializeField] private EnemyCombat enemyCombat;
    [SerializeField] private Animator anim;

    [Header("Combat")]
    [SerializeField] private float attackRange = 2.5f;
    [SerializeField] private float approachDistance = 8f;
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private float windupDuration = 0.5f;
    [SerializeField] private float attackDuration = 0.65f;
    [SerializeField] private float recoveryDuration = 0.6f;
    [SerializeField] private float timingVariation = 0.25f;

    [Header("Attack Priority")]
    [Tooltip("Higher values get preference for attack slots.")]
    [SerializeField] private int attackPriority = 0;

    [Header("Circling")]
    [SerializeField] private float circleRadius = 5f;
    [SerializeField] private float circleCorrection = 1.5f;
    [SerializeField] private float circleSpeedVariation = 0.3f;
    [SerializeField] private float directionChangeTime = 3f;
    [SerializeField, Range(0.1f, 1f)]
    private float circleMovementSpeed = 0.4f;

    [Header("Responsive Circling")]
    [SerializeField] private float retreatDistance = 1.5f;
    [SerializeField] private float retreatStrength = 0.6f;
    [SerializeField] private float facingVariation = 0.15f;

    [Header("Attacker Switching")]
    [SerializeField] private float releaseAttackDistance = 8f;
    [SerializeField] private float closeEnoughToRejoin = 4f;

    [Header("Player Engagement")]
    [SerializeField] private float playerEngageDistance = 3.5f;
    [SerializeField] private float engagementBuffer = 0.5f;

    [Header("Animation")]
    [Tooltip("How quickly walking animations blend.")]
    [SerializeField] private float animationSmoothTime = 0.15f;

    private EnemyState currentState = EnemyState.Approach;

    private HealthSystem health;
    private KinematicCharacterMotor motor;

    private float stateTimer;
    private float cooldownTimer;
    private float directionTimer;

    private float preferredRadius;
    private float personalSpeed;
    private float orbitDirection;

    private Vector3 previousPlayerPosition;
    private Vector3 playerVelocity;
    private Vector3 smoothedCircleDirection;
    private Vector3 circleDirectionVelocity;

    private bool hasAttackSlot;

    private Vector3 targetPoint;
    private Transform cachedDragonTarget;
    private Collider[] dragonColliders;

    private bool IsTargetingDragon()
    {
        return DragonManager.Instance != null &&
               DragonManager.Instance.IsMounted &&
               DragonManager.Instance.Dragon != null &&
               blackboard.target == DragonManager.Instance.Dragon.transform;
    }

    private HealthSystem GetDragonHealth()
    {
        GameObject dragon = DragonManager.Instance.Dragon;
        HealthSystem result = dragon.GetComponent<HealthSystem>();
        if (result == null) result = dragon.GetComponentInChildren<HealthSystem>();
        if (result == null) result = dragon.GetComponentInParent<HealthSystem>();
        return result;
    }

    // Find the closest damageable part of the mounted dragon.
    private Vector3 GetTargetPoint()
    {
        Transform target = blackboard.target;
        if (!IsTargetingDragon())
            return target.position;

        if (cachedDragonTarget != target)
        {
            cachedDragonTarget = target;
            dragonColliders = target.GetComponentsInChildren<Collider>(true);
        }

        HealthSystem targetHealth = GetDragonHealth();
        Vector3 origin = transform.position + Vector3.up;
        Vector3 closest = target.position;
        float bestDistance = float.MaxValue;

        foreach (Collider body in dragonColliders)
        {
            if (body == null || !body.enabled || !body.gameObject.activeInHierarchy ||
                body.GetComponent<Damage>() != null ||
                (body.GetComponentInParent<HealthSystem>() != null &&
                 body.GetComponentInParent<HealthSystem>() != targetHealth))
                continue;

            // ClosestPoint supports primitive and convex mesh colliders.
            if (!(body is BoxCollider || body is SphereCollider ||
                  body is CapsuleCollider || (body is MeshCollider mesh && mesh.convex)))
                continue;

            Vector3 point = body.ClosestPoint(origin);
            float distance = (point - origin).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                closest = point;
            }
        }

        return closest;
    }

    public int AttackPriority => attackPriority;

    public float DistanceToTarget =>
        blackboard != null
        ? blackboard.distanceToTarget
        : float.MaxValue;

    public bool IsCommittedToAttack =>
        currentState == EnemyState.Windup ||
        currentState == EnemyState.Attack ||
        currentState == EnemyState.Recovery;

    public bool CanReceiveAttackSlot =>
        isActiveAndEnabled &&
        blackboard != null &&
        blackboard.target != null &&
        (health == null || !health.IsDead) &&
        DistanceToTarget <= approachDistance &&
        !IsCommittedToAttack;

    private void Start()
    {
        combatManager = FindFirstObjectByType<EnemyCombatManager>();
        
        if (blackboard == null)
            blackboard = GetComponent<EnemyBlackboard>();

        if (movement == null)
            movement = GetComponent<EnemyMovement>();

        if (enemyCombat == null)
            enemyCombat = GetComponent<EnemyCombat>();
        if (enemyCombat == null)
            enemyCombat = GetComponentInChildren<EnemyCombat>();

        if (combatManager == null)
            combatManager = FindFirstObjectByType<EnemyCombatManager>();

        if (anim == null)
            anim = GetComponentInChildren<Animator>();

        health = GetComponent<HealthSystem>();
        motor = GetComponent<KinematicCharacterMotor>();

        if (blackboard != null && blackboard.target == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                blackboard.target = player.transform;
        }

        if (combatManager != null)
            combatManager.RegisterEnemy(this);

        preferredRadius =
            circleRadius * Random.Range(0.85f, 1.2f);

        personalSpeed = Random.Range(
            1f - circleSpeedVariation,
            1f + circleSpeedVariation
        );

        orbitDirection = Random.value < 0.5f ? -1f : 1f;

        directionTimer = Random.Range(
            1f,
            Mathf.Max(1f, directionChangeTime)
        );

        if (blackboard != null && blackboard.target != null)
            previousPlayerPosition = blackboard.target.position;
    }

    private void Update()
    {
        // Both the human and dragon use the Player tag.
        // Follow the character that is currently being controlled.
        if (blackboard != null && DragonManager.Instance != null)
        {
            Transform target = DragonManager.Instance.ActiveCombatTarget;
            if (blackboard.target != target)
            {
                ReleaseAttackSlot();
                blackboard.target = target;
                currentState = EnemyState.Approach;
                stateTimer = 0f;
                if (target != null)
                    previousPlayerPosition = target.position;
                playerVelocity = Vector3.zero;
            }
        }

        if (movement == null ||
            blackboard == null ||
            blackboard.target == null ||
            (health != null && health.IsDead))
        {
            ReleaseAttackSlot();

            if (movement != null)
                movement.StopMovement();

            return;
        }

        HealthSystem targetHealth =
            IsTargetingDragon() ? GetDragonHealth() :
            blackboard.target.GetComponent<HealthSystem>();

        if (targetHealth != null && targetHealth.IsDead)
        {
            ReleaseAttackSlot();
            movement.StopMovement();
            return;
        }

        targetPoint = GetTargetPoint();
        Vector3 offset = targetPoint - transform.position;

        // Keep human combat horizontal, but check height for dragon attacks.
        if (DragonManager.Instance != null && DragonManager.Instance.IsMounted)
            offset = targetPoint - (transform.position + Vector3.up);
        else
            offset.y = 0f;

        blackboard.distanceToTarget = offset.magnitude;

        blackboard.targetInRange =
            blackboard.distanceToTarget <= approachDistance;

        hasAttackSlot =
            combatManager != null &&
            combatManager.IsAttacker(this);

        blackboard.canAttack =
            hasAttackSlot ||
            (combatManager != null &&
             combatManager.CanAttack(this));

        blackboard.isAttacking =
            currentState == EnemyState.Windup ||
            currentState == EnemyState.Attack;

        UpdateAnimations();

        Vector3 position = blackboard.target.position;

        playerVelocity =
            (position - previousPlayerPosition) /
            Mathf.Max(Time.deltaTime, 0.001f);

        previousPlayerPosition = position;

        cooldownTimer -= Time.deltaTime;
        directionTimer -= Time.deltaTime;

        if (directionTimer <= 0f)
        {
            if (Random.value < 0.4f)
                orbitDirection *= -1f;

            directionTimer = Random.Range(
                directionChangeTime * 0.6f,
                directionChangeTime * 1.4f
            );
        }

        RunBehavior();
    }

    
    
    private Vector2 currentAnimationDirection = Vector2.zero;

    private void UpdateAnimations()
    {
        if (anim == null || motor == null || movement == null)
            return;

        // Get the actual movement from KCC.
        Vector3 velocity = motor.Velocity;
        velocity.y = 0f;

        Vector3 localVelocity =
            transform.InverseTransformDirection(velocity);

        Vector2 direction = new Vector2(
            localVelocity.x,
            localVelocity.z
        );

        // Check whether the enemy is actually moving.
        bool isMoving = direction.magnitude > 0.1f;

        if (isMoving)
        {
            direction.Normalize();

            // Only change animation direction when the
            // enemy is moving noticeably differently.
            if (Vector2.Distance(
                    currentAnimationDirection,
                    direction) > 0.25f)
            {
                currentAnimationDirection = direction;
            }
        }
        else
        {
            // Return to Idle when movement stops.
            currentAnimationDirection = Vector2.zero;
        }

        // Smoothly blend toward the selected direction.
        anim.SetFloat(
            "MoveX",
            currentAnimationDirection.x,
            0.15f,
            Time.deltaTime
        );

        anim.SetFloat(
            "MoveY",
            currentAnimationDirection.y,
            0.15f,
            Time.deltaTime
        );
    }



    private void RunBehavior()
    {
        float distance = blackboard.distanceToTarget;

        if (currentState == EnemyState.Windup)
        {
            Windup();
            return;
        }

        if (currentState == EnemyState.Attack)
        {
            Attack();
            return;
        }

        if (currentState == EnemyState.Recovery)
        {
            Recovery();
            return;
        }

        if (distance > approachDistance)
        {
            ReleaseAttackSlot();
            currentState = EnemyState.Approach;
            movement.StopMovement();
            return;
        }

        if (hasAttackSlot && distance > releaseAttackDistance)
        {
            ReleaseAttackSlot();
            currentState = EnemyState.Circle;
        }

        if (hasAttackSlot &&
            combatManager != null &&
            combatManager.TrySwitchAttacker(this, distance))
        {
            hasAttackSlot = false;
            currentState = EnemyState.Circle;
        }

        if (!hasAttackSlot &&
            combatManager != null &&
            combatManager.TryGetAttackPriority(this))
        {
            hasAttackSlot = true;
            currentState = EnemyState.Approach;
        }

        if (!hasAttackSlot &&
            combatManager != null &&
            combatManager.TryStartAttacking(this))
        {
            hasAttackSlot = true;
            currentState = EnemyState.Approach;
        }

        if (hasAttackSlot)
        {
            EngagePlayer();
        }
        else
        {
            currentState = EnemyState.Circle;
            Circle();
        }
    }

    private bool ShouldBecomeAttacker()
    {
        return blackboard.distanceToTarget <=
            playerEngageDistance + engagementBuffer;
    }

    private void EngagePlayer()
    {
        Vector3 toPlayer =
            targetPoint - transform.position;

        toPlayer.y = 0f;

        movement.SetFacing(toPlayer);

        if (blackboard.distanceToTarget > attackRange)
        {
            movement.SetMovement(toPlayer);
            currentState = EnemyState.Approach;
            return;
        }

        movement.StopMovement();

        if (cooldownTimer <= 0f)
        {
            currentState = EnemyState.Windup;

            stateTimer = Mathf.Max(
                0.01f,
                windupDuration +
                Random.Range(-timingVariation, timingVariation)
            );
        }
    }

    private void Windup()
    {
        movement.StopMovement();

        movement.SetFacing(
            targetPoint - transform.position
        );

        stateTimer -= Time.deltaTime;

        if (stateTimer > 0f)
            return;

        if (DragonManager.Instance != null && DragonManager.Instance.IsMounted &&
            blackboard.distanceToTarget > attackRange)
        {
            currentState = EnemyState.Approach;
            return;
        }

        currentState = EnemyState.Attack;
        stateTimer = attackDuration;

        if (enemyCombat != null)
        {
            if (IsTargetingDragon())
            {
                enemyCombat.PerformDragonAttack(GetDragonHealth());
            }
            else
            {
                enemyCombat.PerformAttack();
            }
        }
    }

    private void Attack()
    {
        movement.StopMovement();

        stateTimer -= Time.deltaTime;

        if (stateTimer > 0f)
            return;

        currentState = EnemyState.Recovery;
        stateTimer = recoveryDuration;
        cooldownTimer = Mathf.Max(0.1f, attackCooldown + Random.Range(-timingVariation, timingVariation));

        if (enemyCombat != null)
            enemyCombat.StopWeaponDamage();
    }

    private void Recovery()
    {
        movement.StopMovement();

        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
            currentState = EnemyState.Approach;
    }

    private void Circle()
    {
        Vector3 fromPlayer =
            transform.position - targetPoint;

        fromPlayer.y = 0f;

        if (fromPlayer.sqrMagnitude < 0.001f)
            fromPlayer = transform.forward;

        Vector3 radial = fromPlayer.normalized;

        Vector3 tangent =
            Vector3.Cross(Vector3.up, radial) * orbitDirection;

        float distanceError =
            blackboard.distanceToTarget - preferredRadius;

        Vector3 desired =
            tangent - radial * distanceError * circleCorrection;

        if (blackboard.distanceToTarget < retreatDistance)
            desired += radial * retreatStrength;

        if (Vector3.Dot(playerVelocity, radial) > 0.5f &&
            ShouldBecomeAttacker())
        {
            desired =
                -radial * 0.25f +
                tangent * 0.25f;
        }

        smoothedCircleDirection = Vector3.SmoothDamp(
            smoothedCircleDirection,
            desired.normalized,
            ref circleDirectionVelocity,
            0.2f
        );

        movement.SetMovement(
            smoothedCircleDirection,
            circleMovementSpeed * personalSpeed
        );

        Vector3 facing =
            targetPoint -
            transform.position +
            smoothedCircleDirection * facingVariation;

        movement.SetFacing(facing);
    }

    private void ReleaseAttackSlot()
    {
        if (combatManager != null)
            combatManager.StopAttacking(this);

        hasAttackSlot = false;
    }

    private void OnDisable()
    {
        ReleaseAttackSlot();

        if (combatManager != null)
            combatManager.UnregisterEnemy(this);

        if (movement != null)
            movement.StopMovement();

        if (enemyCombat != null)
            enemyCombat.StopWeaponDamage();
    }

    /*private void OnDrawGizmos()
    {
        if (UnityEditor.Selection.activeTransform == null ||
            !UnityEditor.Selection.activeTransform.IsChildOf(transform))
            return;
        
        Gizmos.DrawWireSphere(this.transform.position, approachDistance);
    }*/
}

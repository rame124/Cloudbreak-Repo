
using System.Collections.Generic;
using KinematicCharacterController;
using UnityEngine;

[RequireComponent(typeof(KinematicCharacterMotor))]
public class EnemyMovement : MonoBehaviour, ICharacterController
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    public float MoveSpeed => moveSpeed;

    [SerializeField] private float movementSharpness = 15f;
    [SerializeField] private float rotationSharpness = 8f;
    [SerializeField] private float gravity = -30f;

    [Header("Separation")]
    [SerializeField] private float separationDistance = 1.8f;
    [SerializeField] private float separationStrength = 2f;
    [SerializeField] private float separationSmoothTime = 0.2f;

    private static readonly List<EnemyMovement> allEnemies =
        new List<EnemyMovement>();

    private KinematicCharacterMotor motor;
    private HealthSystem health;

    private Vector3 moveDirection;
    private Vector3 facingDirection;
    private Vector3 smoothedSeparation;
    private Vector3 separationVelocity;

    private float personalRotationSharpness;

    // New: Wing Beat knockback.
    private Vector3 knockbackDirection;
    private float knockbackSpeed;
    private float knockbackTimer;
    private float knockbackDuration;

    public float NormalizedSpeed =>
        motor != null && moveSpeed > 0f
        ? new Vector3(
            motor.Velocity.x,
            0f,
            motor.Velocity.z
        ).magnitude / moveSpeed
        : 0f;

    private void Awake()
    {
        motor = GetComponent<KinematicCharacterMotor>();
        motor.CharacterController = this;

        health = GetComponent<HealthSystem>();

        facingDirection = transform.forward;

        personalRotationSharpness =
            rotationSharpness * Random.Range(0.75f, 1.25f);
    }

    private void OnEnable()
    {
        if (!allEnemies.Contains(this))
            allEnemies.Add(this);
    }

    private void OnDisable()
    {
        allEnemies.Remove(this);
        StopMovement();
    }

    // New: called by the dragon's wing attack.
    public void ApplyKnockback(
        Vector3 direction,
        float distance,
        float duration)
    {
        if (!isActiveAndEnabled ||
            (health != null && health.IsDead))
        {
            return;
        }

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        knockbackDirection = direction.normalized;

        knockbackDuration = Mathf.Max(0.1f, duration);
        knockbackTimer = knockbackDuration;

        // The speed is chosen to travel roughly the
        // requested distance during the knockback.
        knockbackSpeed = Mathf.Max(0f, distance) /
                         knockbackDuration;

        moveDirection = Vector3.zero;

        smoothedSeparation = Vector3.zero;
        separationVelocity = Vector3.zero;

        Debug.Log(name + " knocked back by Dragon Wing Beat.");
    }

    public void SetMovement(
        Vector3 direction,
        float speedMultiplier = 1f)
    {
        if (!isActiveAndEnabled ||
            (health != null && health.IsDead))
        {
            StopMovement();
            return;
        }

        // Ignore AI movement during knockback.
        if (knockbackTimer > 0f)
            return;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f ||
            speedMultiplier <= 0f)
        {
            StopMovement();
            return;
        }

        direction = direction.normalized;

        Vector3 separation = Vector3.zero;

        foreach (EnemyMovement enemy in allEnemies)
        {
            if (enemy == null ||
                enemy == this ||
                !enemy.isActiveAndEnabled)
            {
                continue;
            }

            Vector3 offset =
                transform.position - enemy.transform.position;

            offset.y = 0f;

            float distance = offset.magnitude;

            if (distance > 0.001f &&
                distance < separationDistance)
            {
                separation += offset.normalized *
                    (1f - distance / separationDistance);
            }
        }

        smoothedSeparation = Vector3.SmoothDamp(
            smoothedSeparation,
            separation,
            ref separationVelocity,
            separationSmoothTime
        );

        moveDirection = Vector3.ClampMagnitude(
            direction + smoothedSeparation * separationStrength,
            1f
        ) * Mathf.Clamp01(speedMultiplier);
    }

    public void SetFacing(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
            facingDirection = direction.normalized;
    }

    public void StopMovement()
    {
        moveDirection = Vector3.zero;
        smoothedSeparation = Vector3.zero;
        separationVelocity = Vector3.zero;

        if (motor != null && knockbackTimer <= 0f)
        {
            Vector3 velocity = motor.BaseVelocity;

            velocity.x = 0f;
            velocity.z = 0f;

            motor.BaseVelocity = velocity;
        }
    }

    public void UpdateRotation(
        ref Quaternion currentRotation,
        float deltaTime)
    {
        if (!isActiveAndEnabled ||
            (health != null && health.IsDead))
        {
            return;
        }

        // Do not rotate toward the AI target while being pushed.
        if (knockbackTimer > 0f)
            return;

        if (facingDirection.sqrMagnitude > 0.001f)
        {
            currentRotation = Quaternion.Slerp(
                currentRotation,
                Quaternion.LookRotation(facingDirection),
                1f - Mathf.Exp(
                    -personalRotationSharpness * deltaTime
                )
            );
        }
    }

    public void UpdateVelocity(
        ref Vector3 currentVelocity,
        float deltaTime)
    {
        if (!isActiveAndEnabled)
        {
            currentVelocity = Vector3.zero;
            return;
        }

        if (health != null && health.IsDead)
        {
            moveDirection = Vector3.zero;
            knockbackTimer = 0f;

            if (motor.GroundingStatus.IsStableOnGround)
            {
                currentVelocity = Vector3.zero;
            }
            else
            {
                currentVelocity.x = 0f;
                currentVelocity.z = 0f;
                currentVelocity.y += gravity * deltaTime;
            }

            return;
        }

        // New: Wing Beat takes priority over normal AI movement.
        if (knockbackTimer > 0f)
        {
            knockbackTimer = Mathf.Max(
                0f,
                knockbackTimer - deltaTime
            );

            // Smoothly slow down toward the end.
            float strength = Mathf.Clamp01(
                knockbackTimer / knockbackDuration
            );

            // Higher initial speed compensates for slowing down.
            Vector3 pushVelocity =
                knockbackDirection * knockbackSpeed *
                (0.5f + strength);

            if (motor.GroundingStatus.IsStableOnGround)
            {
                currentVelocity = Vector3.ProjectOnPlane(
                    pushVelocity,
                    motor.GroundingStatus.GroundNormal
                );
            }
            else
            {
                currentVelocity.x = pushVelocity.x;
                currentVelocity.z = pushVelocity.z;
                currentVelocity.y += gravity * deltaTime;
            }

            return;
        }

        // Original AI movement.
        Vector3 target = moveDirection * moveSpeed;

        if (motor.GroundingStatus.IsStableOnGround)
        {
            if (moveDirection.sqrMagnitude < 0.001f)
            {
                currentVelocity = Vector3.zero;
                return;
            }

            target = Vector3.ProjectOnPlane(
                target,
                motor.GroundingStatus.GroundNormal
            );

            currentVelocity = Vector3.Lerp(
                currentVelocity,
                target,
                1f - Mathf.Exp(-movementSharpness * deltaTime)
            );
        }
        else
        {
            currentVelocity.x = target.x;
            currentVelocity.z = target.z;
            currentVelocity.y += gravity * deltaTime;
        }
    }

    public void BeforeCharacterUpdate(float deltaTime) { }

    public void PostGroundingUpdate(float deltaTime) { }

    public void AfterCharacterUpdate(float deltaTime) { }

    public bool IsColliderValidForCollisions(Collider coll)
    {
        if (coll.transform == transform ||
            coll.transform.IsChildOf(transform))
        {
            return false;
        }

        return true;
    }

    public void OnGroundHit(
        Collider hitCollider,
        Vector3 hitNormal,
        Vector3 hitPoint,
        ref HitStabilityReport report) { }

    public void OnMovementHit(
        Collider hitCollider,
        Vector3 hitNormal,
        Vector3 hitPoint,
        ref HitStabilityReport report) { }

    public void ProcessHitStabilityReport(
        Collider hitCollider,
        Vector3 hitNormal,
        Vector3 hitPoint,
        Vector3 atCharacterPosition,
        Quaternion atCharacterRotation,
        ref HitStabilityReport report) { }

    public void OnDiscreteCollisionDetected(Collider hitCollider) { }
}

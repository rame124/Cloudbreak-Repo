
using KinematicCharacterController;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(KinematicCharacterMotor))]
public class CharacterMovement : MonoBehaviour, ICharacterController
{
    [Header("Movement Stats")]
    [SerializeField] private float walkSpeed = 10f;
    [SerializeField] private float jumpSpeed = 10f;
	[SerializeField] private int maxJumps = 2;
    private float baseWalkSpeed;
    private bool inBoundary;
    private float waterInwardSpeed;
    
    private bool inWater;
    private Vector3 waterEntryDirection;
    public bool InWater => inWater;

    [Header("Air Movement")]
    [Tooltip("How quickly movement input can change horizontal velocity in the air. Zero preserves jump momentum without steering.")]
    [SerializeField, Min(0f)] private float airAcceleration = 8f;
    [SerializeField] private float secondJumpGravityTime = 0.05f;

    [Header("Dash Settings")]
    [Tooltip("Speed of the dash in world units per second.")]
    [SerializeField] private float dashSpeed = 22f;
    [Tooltip("How long the dash lasts in seconds.")]
    [SerializeField] private float dashDuration = 0.2f;
    [Tooltip("Time after a dash before another dash can start.")]
    [SerializeField] private float dashCooldown = 0.8f;

    [Header("Dash VFX")]
    [Tooltip("Optional particle or trail effect prefab played during a dash.")]
    [SerializeField] private GameObject dashTrailPrefab;
    [Tooltip("Optional attachment point. Defaults to the player transform.")]
    [SerializeField] private Transform dashTrailPosition;
    [Tooltip("Time for remaining particles and trails to fade after a dash.")]
    [SerializeField] private float dashTrailCleanupTime = 2f;
    [SerializeField] private GameObject dashSFX;

    private GameObject activeDashTrail;

    [Header("KCC Stats")]
    [SerializeField] private Vector3 gravity = new Vector3(0f, -36f, 0f);
    [SerializeField] private float maxStableMoveSpeed = 10f;
    [SerializeField] private float stableMovementSharpness = 15f;
    [SerializeField] private float orientationSharpness = 10f;

    [SerializeField] private Transform humanCamera;
    [SerializeField] private Animator anim;

    private KinematicCharacterMotor motor;
    private InputAction jumpInput;
	private int jumpsRemaining;
    private InputAction dashInput;
    private Vector3 dashDirection;
    private float dashTimeRemaining;
    private float gravityPauseTimer = 0f;
    private float nextDashTime;
    private bool dashRequested;
    private bool dashWasMoving;
    private bool dashBlocked;
    private float dashVerticalBeforeCollision;
    private CapsuleCollider dashCapsule;
    private readonly RaycastHit[] dashHits = new RaycastHit[32];
    private HealthSystem health;

    private InputAction sprintInput;

    public bool IsDashing => dashRequested || dashTimeRemaining > 0f;

    private Vector2 movement;
    private bool jumping;
    private bool canMove = true;

    Animator animator;
    bool isRunning;

	private Stamina stamina;

    public void SetCanMove(bool value)
    {
        canMove = value;

        if (!canMove)
        {
            movement = Vector2.zero;
            jumping = false;
            CancelDash();
        }
    }

    private void Awake()
    {
        motor = GetComponent<KinematicCharacterMotor>();
        motor.CharacterController = this;
        health = GetComponent<HealthSystem>();
        dashCapsule = GetComponent<CapsuleCollider>();
		stamina = GetComponent<Stamina>();

        baseWalkSpeed = walkSpeed;

        if (anim == null)
            anim = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Confined;
		jumpsRemaining = maxJumps;
    }

    private void OnEnable()
    {
        jumpInput = InputSystem.actions?.FindAction("Jump");
        sprintInput = InputSystem.actions["Sprint"];

        sprintInput.performed += StartSprint;
        
        if (jumpInput != null)
            jumpInput.performed += JumpPressed;

        dashInput = InputSystem.actions?.FindAction("Dash");
        if (dashInput != null)
            dashInput.performed += DashPressed;
        else
            Debug.LogWarning("Dash input action was not found.");
    }

    private void OnDisable()
    {
        if (jumpInput != null)
            jumpInput.performed -= JumpPressed;

        if (dashInput != null)
            dashInput.performed -= DashPressed;

        sprintInput.performed -= StartSprint;
        
        CancelDash();

        movement = Vector2.zero;
        jumping = false;
        anim.SetBool("isRunning", false);
    }

    // Play the jump animation only when a jump actually happens.
    private void PlayJumpAnimation()
    {
        if (anim == null)
            return;

        // Allow movement to work even before the Animator is set up.
        foreach (AnimatorControllerParameter parameter in anim.parameters)
        {
            if (parameter.name == "Jump" &&
                parameter.type == AnimatorControllerParameterType.Trigger)
            {
                anim.SetTrigger("Jump");
                return;
            }
        }
    }

    private void JumpPressed(InputAction.CallbackContext context)
    {
        if (canMove && !IsDashing)
            jumping = true;
    }

    private void StartSprint(InputAction.CallbackContext context)
    {

        /*if (!InputStateTracker.Instance.usingController && !context.performed)
            walkSpeed = baseWalkSpeed;*/

        if (Mathf.Approximately(baseWalkSpeed, walkSpeed))
        {
            walkSpeed = baseWalkSpeed * 2f;
        }
        else
        {
            walkSpeed = baseWalkSpeed;
        }

        
    }

    // Capture the current input when Dash is pressed, not last frame's input.
    private void DashPressed(InputAction.CallbackContext context)
    {
        if (!canMove || IsDashing || Time.timeScale <= 0f ||
            Time.time < nextDashTime || !motor.isActiveAndEnabled ||
            DragonMovement.IsBeingRidden || (health != null && health.IsDead))
            return;

        InputAction move = InputSystem.actions?.FindAction("Move");
        movement = move != null ? move.ReadValue<Vector2>() : Vector2.zero;
        dashDirection = GetMoveDirection();

        // With no movement input, dash in the character's forward direction.
        if (dashDirection.sqrMagnitude < 0.01f)
            dashDirection = Vector3.ProjectOnPlane(
                transform.forward, motor.CharacterUp);

        if (dashDirection.sqrMagnitude < 0.001f)
            return;

        dashDirection.Normalize();
		if (stamina != null && !stamina.TryUseDash())
    		return;
        dashRequested = true;
        jumping = false;
    }

    private void CancelDash()
    {
        dashRequested = false;
        dashTimeRemaining = 0f;
        dashWasMoving = false;
        dashBlocked = false;
        StopDashTrail();
    }

    // Spawn a fresh effect so previous trails can finish fading independently.
    private void StartDashTrail()
    {
        StopDashTrail();
        if (dashTrailPrefab == null)
            return;

        Transform anchor = dashTrailPosition != null
            ? dashTrailPosition : transform;

        activeDashTrail = Instantiate(dashTrailPrefab, anchor.position,
            Quaternion.LookRotation(dashDirection, motor.CharacterUp), anchor);

        foreach (ParticleSystem particles in activeDashTrail.GetComponentsInChildren<ParticleSystem>())
            particles.Play(false);

        foreach (TrailRenderer trail in activeDashTrail.GetComponentsInChildren<TrailRenderer>())
        {
            trail.Clear();
            trail.emitting = true;
        }
    }

    // Stop new particles, but let existing particles and trails fade out.
    private void StopDashTrail()
    {
        if (activeDashTrail == null)
            return;

        foreach (ParticleSystem particles in activeDashTrail.GetComponentsInChildren<ParticleSystem>())
            particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);

        foreach (TrailRenderer trail in activeDashTrail.GetComponentsInChildren<TrailRenderer>())
            trail.emitting = false;

        activeDashTrail.transform.SetParent(null, true);
        Destroy(activeDashTrail, Mathf.Max(0f, dashTrailCleanupTime));
        activeDashTrail = null;
    }

    private void Update()
    {
        InputAction move = InputSystem.actions?.FindAction("Move");

        movement = canMove && move != null
            ? move.ReadValue<Vector2>()
            : Vector2.zero;

        if (movement != Vector2.zero || IsDashing)
        {
            anim.SetBool("isRunning", true);
        }
        else
        {
            anim.SetBool("isRunning", false);
        }

        // Tell the Animator when the character is on the ground.
        if (anim != null)
        {
            anim.SetBool("Grounded", motor.GroundingStatus.IsStableOnGround);
        }
    }

    private Vector3 GetMoveDirection()
    {
        if (humanCamera == null)
            return Vector3.zero;

        Vector3 forward = Vector3.ProjectOnPlane(
            humanCamera.forward,
            motor.CharacterUp
        ).normalized;

        Vector3 right = Vector3.ProjectOnPlane(
            humanCamera.right,
            motor.CharacterUp
        ).normalized;

        return Vector3.ClampMagnitude(
            forward * movement.y + right * movement.x,
            1f
        );
    }

    public void UpdateRotation(
        ref Quaternion currentRotation,
        float deltaTime)
    {
        if (!canMove)
            return;

        // Keep facing stable during the dash, without locking the camera.
        if (IsDashing)
            return;

        Vector3 direction = GetMoveDirection();

        if (direction.sqrMagnitude < 0.1f)
            return;

        Quaternion target = Quaternion.LookRotation(
            direction.normalized,
            motor.CharacterUp
        );

        currentRotation = Quaternion.Slerp(
            currentRotation,
            target,
            1f - Mathf.Exp(-orientationSharpness * deltaTime)
        );
    }

    public void UpdateVelocity(
        ref Vector3 currentVelocity,
        float deltaTime)
    {
        // Stop horizontal movement after death.
        if (!canMove)
        {
            if (motor.GroundingStatus.IsStableOnGround)
            {
                currentVelocity = Vector3.zero;
            }
            else
            {
                currentVelocity += gravity * deltaTime;

                currentVelocity = Vector3.Project(
                    currentVelocity,
                    motor.CharacterUp
                );
            }

            return;
        }

        // Start and run the dash inside KCC's normal velocity update.
        if (dashRequested)
        {
            dashRequested = false;
            dashTimeRemaining = Mathf.Max(0.01f, dashDuration);
            nextDashTime = Time.time + dashTimeRemaining + Mathf.Max(0f, dashCooldown);
            dashBlocked = false;
            StartDashTrail();
            // ANIMATION: Trigger a dash animation here when one is available.
            Instantiate(
                dashSFX,
                transform.position,
                Quaternion.identity);
            AudioSource audioSource = dashSFX.GetComponent<AudioSource>();
            
        }

        if (dashTimeRemaining > 0f)
        {
            dashWasMoving = true;
            Vector3 up = motor.CharacterUp;
            bool grounded = motor.GroundingStatus.IsStableOnGround;
            Vector3 direction = dashDirection;
            Vector3 vertical = Vector3.zero;

            if (grounded)
            {
                jumpsRemaining = maxJumps;
                direction = motor.GetDirectionTangentToSurface(
                    dashDirection, motor.GroundingStatus.GroundNormal);
            }
            else
            {
                vertical = Vector3.Project(
                    currentVelocity + gravity * deltaTime, up);
            }

            // Check the next dash step before KCC can redirect it up a cliff.
            float speed = Mathf.Max(0f, dashSpeed);
            if (dashBlocked || DashHitsSteepSurface(direction, speed * deltaTime))
            {
                // Preserve genuine jump/fall velocity, not upward collision boost.
                if (dashBlocked && !grounded)
                    vertical = up * Mathf.Min(Vector3.Dot(vertical, up),
                        dashVerticalBeforeCollision + Vector3.Dot(gravity, up) * deltaTime);

                CancelDash();
                currentVelocity = vertical;
                return;
            }

            currentVelocity = RestrictWaterVelocity(direction * speed + vertical);
            dashVerticalBeforeCollision = grounded ? 0f : Vector3.Dot(vertical, up);
            dashTimeRemaining = Mathf.Max(0f, dashTimeRemaining - deltaTime);
            return;
        }

        // Remove leftover dash speed before normal movement resumes.
        if (dashWasMoving)
        {
            dashWasMoving = false;
            StopDashTrail();
            Vector3 vertical = motor.GroundingStatus.IsStableOnGround
                ? Vector3.zero : Vector3.Project(currentVelocity, motor.CharacterUp);
            if (dashBlocked && !motor.GroundingStatus.IsStableOnGround)
                vertical = motor.CharacterUp * Mathf.Min(
                    Vector3.Dot(vertical, motor.CharacterUp), dashVerticalBeforeCollision);
            dashBlocked = false;
            currentVelocity = vertical;
        }

        if (motor.GroundingStatus.IsStableOnGround)
        {
          jumpsRemaining = maxJumps;
            Vector3 normal =
                motor.GroundingStatus.GroundNormal;

            float magnitude = currentVelocity.magnitude;

            currentVelocity =
                motor.GetDirectionTangentToSurface(
                    currentVelocity,
                    normal
                ) * magnitude;

            Vector3 direction = GetMoveDirection();

            Vector3 target = Vector3.ProjectOnPlane(
                direction,
                normal
            ).normalized * (walkSpeed * direction.magnitude);

            if (movement.sqrMagnitude < 0.01f)
                target = Vector3.zero;

            // Stop quickly when movement input is released.
            currentVelocity = Vector3.Lerp(
                currentVelocity,
                target,
                1f - Mathf.Exp(
                    -stableMovementSharpness *
                    (movement.sqrMagnitude < 0.01f ? 2f : 1f) *
                    deltaTime
                )
            );

            // Use the same slope check as the dash for walking and sprinting.
            if (DashHitsSteepSurface(currentVelocity,
                currentVelocity.magnitude * deltaTime))
            {
                currentVelocity = Vector3.zero;
            }

            if (jumping)
            {
                currentVelocity += motor.CharacterUp * jumpSpeed;
                motor.ForceUnground();
                PlayJumpAnimation();
             jumpsRemaining--;
                jumping = false;
            }
        }
        else
        {
            if (jumping && jumpsRemaining > 0)
            {
                Vector3 verticalVelocity = Vector3.Project(
                    currentVelocity,
                    motor.CharacterUp
                );

                currentVelocity -= verticalVelocity;
                currentVelocity += motor.CharacterUp * jumpSpeed;

                motor.ForceUnground();
                PlayJumpAnimation();

                // Only trigger on the second jump
                if (jumpsRemaining == 1)
                {
                    gravityPauseTimer = secondJumpGravityTime;
                }

                jumpsRemaining--;
                jumping = false;
            }
            if (gravityPauseTimer > 0f)
            {
                gravityPauseTimer -= deltaTime;
            }
            else
            {
                currentVelocity += gravity * deltaTime;
            }

            Vector3 vertical = Vector3.Project(
                currentVelocity,
                motor.CharacterUp
            );

            Vector3 horizontal = currentVelocity - vertical;

            // Keep takeoff momentum when no movement input is held.
            // In the air, input can only gradually change horizontal velocity.
            if (movement.sqrMagnitude >= 0.01f)
            {
                Vector3 target = GetMoveDirection() * walkSpeed;

                horizontal = Vector3.MoveTowards(
                    horizontal,
                    target,
                    Mathf.Max(0f, airAcceleration) * Mathf.Lerp(0.5f, 1f, deltaTime)
                );
            }

            // Do not let air steering push the player up a steep mountain.
            // Keep the vertical jump and falling velocity unchanged.
            if (DashHitsSteepSurface(horizontal,
                horizontal.magnitude * deltaTime))
            {
                horizontal = Vector3.zero;
            }

            currentVelocity = horizontal + vertical;
        }

        currentVelocity = RestrictWaterVelocity(currentVelocity);

    }

    // Only block steep surfaces that the dash is actually moving into.
    private bool IsSteepDashObstacle(Vector3 normal, Vector3 direction)
    {
        return Vector3.Angle(normal, motor.CharacterUp) > motor.MaxStableSlopeAngle
            && Vector3.Dot(direction, normal) < -0.01f;
    }

    private bool DashHitsSteepSurface(Vector3 direction, float distance)
    {
        if (dashCapsule == null || distance <= 0f || direction.sqrMagnitude < 0.001f)
            return false;

        // KCC uses an upright capsule. Use its current simulated position.
        Vector3 up = motor.CharacterUp;
        Vector3 scale = dashCapsule.transform.lossyScale;
        float radius = dashCapsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float halfHeight = Mathf.Max(radius, dashCapsule.height * Mathf.Abs(scale.y) * 0.5f);
        Vector3 center = motor.TransientPosition + motor.TransientRotation *
            Vector3.Scale(dashCapsule.center, scale);
        Vector3 bottom = center - up * (halfHeight - radius);
        Vector3 top = center + up * (halfHeight - radius);

        // Slightly shrink the cast so touching the floor does not block the dash.
        float skin = Mathf.Min(0.02f, radius * 0.1f);
        int count = Physics.CapsuleCastNonAlloc(bottom, top, radius - skin,
            direction.normalized, dashHits, distance + skin,
            motor.CollidableLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider hit = dashHits[i].collider;
            if (hit == null || hit.transform.IsChildOf(transform) ||
                !IsColliderValidForCollisions(hit))
                continue;

            if (IsSteepDashObstacle(dashHits[i].normal, direction))
                return true;
        }

        return false;
    }

    public void SlowMovement(float speed)
    {

        if(inBoundary)
            return;

        inBoundary = true;

        waterInwardSpeed = Mathf.Max(0f, speed);
        waterEntryDirection = Vector3.ProjectOnPlane(
            motor.Velocity, motor.CharacterUp).normalized;
        if (waterEntryDirection.sqrMagnitude < 0.001f)
            waterEntryDirection = Vector3.ProjectOnPlane(
                GetMoveDirection(), motor.CharacterUp).normalized;
        if (waterEntryDirection.sqrMagnitude < 0.001f)
            waterEntryDirection = Vector3.ProjectOnPlane(
                this.transform.forward, motor.CharacterUp).normalized;

    }
    
    public void ResetSpeed()
    {

        if (!Mathf.Approximately(walkSpeed, baseWalkSpeed))
            walkSpeed = baseWalkSpeed;

        if (inBoundary)
        {
            inBoundary = false;
            waterEntryDirection = Vector3.zero;
        }
    }

    public void EnterWater(float inwardSpeed)
    {

        if (inWater)
            return;

        inWater = true;

        waterInwardSpeed = Mathf.Max(0f, inwardSpeed);
        waterEntryDirection = Vector3.ProjectOnPlane(
            motor.Velocity, motor.CharacterUp).normalized;
        if (waterEntryDirection.sqrMagnitude < 0.001f)
            waterEntryDirection = Vector3.ProjectOnPlane(
                GetMoveDirection(), motor.CharacterUp).normalized;
        if (waterEntryDirection.sqrMagnitude < 0.001f)
            waterEntryDirection = Vector3.ProjectOnPlane(
                this.transform.forward, motor.CharacterUp).normalized;

    }

    public void ExitWater()
    {
        inWater = false;
        waterEntryDirection = Vector3.zero;
    }

    private Vector3 RestrictWaterVelocity(Vector3 velocity)
    {
        if (!inWater && !inBoundary)
            return velocity;

        float inward = Vector3.Dot(velocity, waterEntryDirection);
        if (inward > waterInwardSpeed)
            velocity -= waterEntryDirection * (inward - waterInwardSpeed);
        return velocity;
    }

    public void BeforeCharacterUpdate(float deltaTime) { }

    public void PostGroundingUpdate(float deltaTime) { }

    public void AfterCharacterUpdate(float deltaTime) { }

    public bool IsColliderValidForCollisions(Collider coll)
    {
        if (coll.TryGetComponent(typeof(Damage), out var dam))
        {
            return true;
        }
        if (coll.CompareTag("Enemy"))
            return false;
        if (coll.CompareTag("Player"))
            return false;

        return true;
    }

    public void OnGroundHit(
        Collider collider,
        Vector3 normal,
        Vector3 point,
        ref HitStabilityReport report) { }

    public void OnMovementHit(
        Collider collider,
        Vector3 normal,
        Vector3 point,
        ref HitStabilityReport report)
    {
        // Backup for contacts that the predictive cast misses.
        if (dashWasMoving && IsSteepDashObstacle(normal, dashDirection))
        {
            dashBlocked = true;
            StopDashTrail();
        }
    }

    public void ProcessHitStabilityReport(
        Collider collider,
        Vector3 normal,
        Vector3 point,
        Vector3 position,
        Quaternion rotation,
        ref HitStabilityReport report) { }

    public void OnDiscreteCollisionDetected(Collider collider) { }
}

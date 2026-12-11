
/* Summary
 * Controls how the dragon moves and navigates the world.
 * Code written by Britt Boughan.
 * ChatGPT was utilized to troubleshoot dragon flight.
 */

using KinematicCharacterController;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using Quaternion = UnityEngine.Quaternion;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

[RequireComponent(typeof(KinematicCharacterMotor))]
public class DragonMovement : MonoBehaviour, ICharacterController
{
    [Header("Movement Stats")]
    [SerializeField] private float walkSpeed;
    [SerializeField] private float flySpeed;
    [SerializeField] private float ascendSpeed;
    [SerializeField] private float landingDetectionDistance;
    [SerializeField] private LayerMask groundLayers = ~0;
    private float slowSpeed = 1f;
    private float baseWalkSpeed;
    private float baseFlySpeed;
    private float baseAscendSpeed;

    private bool inBoundary;
    
    private bool inWater;
    private Vector3 waterEntryDirection;
    private float waterInwardSpeed;
    public bool InWater => inWater;

    [Header("Kinematic Controller Stats")]
    [SerializeField] private Vector3 gravity;
    [SerializeField] private float maxStableMoveSpeed;
    [SerializeField] private float stableMovementSharpness;
    [SerializeField] private float stableFlyingMovementSharpness;
    [SerializeField] private float ascendingMovementSharpness;
    [SerializeField] private float flyingRotationSpeed;
    [SerializeField] private float rotationSpeed;

    [Header("Fancy Flying variables")]
    [Tooltip("Sets the minimum and maximum angle the dragon can rotate up and down.")]
    [SerializeField] private Vector2 pitchAngle;
    [SerializeField] private Vector2 rollAngle;
    [SerializeField] private float bodyRotationSharpness;
    [SerializeField] private float bodyResetSharpness;

    private KinematicCharacterMotor motor;

    [Header("Component references")]
    [SerializeField] private Transform dragonBody;
    [SerializeField] private CinemachineCamera groundCamera;
    [SerializeField] private CinemachineCamera flyingCamera;
    [SerializeField] private Transform combatTarget;
    [SerializeField] private Animator dragonAnimator;
    private DragonCombat dragonCombat;
    
    [Header("Combat Variables")]
    [SerializeField] private float disengageDistance = 45f;
    [SerializeField, Range(0.05f, 1f)] private float disengageSpeedMultiplier = 0.25f;
    [SerializeField] private float minimumCombatApproach;
    [SerializeField] private float maximumCombatApproach;
    [SerializeField] private float lowestCombatHeight;
    [SerializeField] private float maximumCombatHeight;

    private Vector2 movement;
    private InputAction takeFlight;
    private InputAction descend;
    private InputAction ascend;

    private static bool isBeingRidden = false;

    private bool isLaunching;
    private bool takeoffInProgress;
    private bool launchImpulseApplied;
    private bool isFlying;
    private bool isAscending;
    private bool isDescending;
    private bool inCombat;
    private bool noStamina;
    private bool stopMovement;

    private Camera camera;
    private CameraManager camManager;

    private RaycastHit[] landingHits = new RaycastHit[8];

    public bool IsFlying => isFlying;
    private Transform harpoonSource;
    private float harpoonEndTime;
    private float harpoonPullSpeed;
    private LineRenderer harpoonRope;
    private Transform harpoonAttachPoint;

    // Other turrets can check whether the dragon already has a rope attached.
    public bool HasHarpoon => harpoonSource != null && harpoonRope != null;
    public bool CanAttachHarpoon => isFlying && isBeingRidden && harpoonSource == null && isActiveAndEnabled;
    private Material ropeMaterial;
    private GameObject attachedHarpoonArrow;

    public void SetHarpoonArrow(GameObject arrow)
    {
        if (!HasHarpoon)
        {
            Destroy(arrow);
            return;
        }

        if (attachedHarpoonArrow != null && attachedHarpoonArrow != arrow)
            Destroy(attachedHarpoonArrow);

        attachedHarpoonArrow = arrow;
    }

    public void AttachHarpoon(Transform source, float duration, float speed)
    {
        if (!CanAttachHarpoon || source == null) return;
        harpoonSource = source;
        // Find the same aim point used by the crossbow, including inactive children.
        harpoonAttachPoint = null;
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            string targetName = child.name.Replace(" ", "").Replace("_", "");
            if (child != transform && string.Equals(targetName, "SHOOTHERE", System.StringComparison.OrdinalIgnoreCase))
            {
                harpoonAttachPoint = child;
                break;
            }
        }
        harpoonEndTime = Time.time + Mathf.Max(0f, duration);
        harpoonPullSpeed = Mathf.Max(0f, speed);
        GameObject rope = new GameObject("Harpoon Rope");
        harpoonRope = rope.AddComponent<LineRenderer>();
        harpoonRope.positionCount = 2;
        harpoonRope.startWidth = harpoonRope.endWidth = 0.09f;
        harpoonRope.startColor = harpoonRope.endColor = new Color(0.45f, 0.28f, 0.15f);
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            ropeMaterial = new Material(shader);
            harpoonRope.sharedMaterial = ropeMaterial;
        }
        UpdateHarpoonRope();
    }

    public bool BreakHarpoon()
    {
        bool attached = harpoonRope != null;
        if (attachedHarpoonArrow != null) Destroy(attachedHarpoonArrow);
        attachedHarpoonArrow = null;
        harpoonSource = null;
        harpoonAttachPoint = null;
        if (harpoonRope != null) Destroy(harpoonRope.gameObject);
        if (ropeMaterial != null) Destroy(ropeMaterial);
        harpoonRope = null;
        ropeMaterial = null;
        return attached;
    }

    private void LateUpdate()
    {
        if (harpoonRope == null) return;
        if (harpoonSource == null || Time.time >= harpoonEndTime || !isFlying || !isBeingRidden)
            BreakHarpoon();
        else UpdateHarpoonRope();
    }

    private void UpdateHarpoonRope()
    {
        harpoonRope.SetPosition(0, harpoonSource.position);
        // Follow the animated attachment point every frame.
        Vector3 attachPosition = harpoonAttachPoint != null && harpoonAttachPoint.IsChildOf(transform)
            ? harpoonAttachPoint.position
            : transform.position + Vector3.up;
        harpoonRope.SetPosition(1, attachPosition);
    }

    private void Awake()
    {
        camera = Camera.main;

        motor = GetComponent<KinematicCharacterMotor>();
        motor.CharacterController = this;

        baseFlySpeed = flySpeed;
        baseWalkSpeed = walkSpeed;
        baseAscendSpeed = ascendSpeed;

        //dragonAnimator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        camManager = CameraManager.Instance;
        dragonCombat = this.GetComponent<DragonCombat>();
    }

    public static void DragonRidden(bool playerMounted)
    {
        isBeingRidden = playerMounted;
    }
    
    public static bool IsBeingRidden => isBeingRidden;

    private void Update()
    {
        if (isBeingRidden && !stopMovement && !takeoffInProgress)
        {
            movement = InputSystem.actions["Move"].ReadValue<Vector2>();
        }
        else
        {
            movement = Vector2.zero;
        }
        
        dragonAnimator.SetBool("isFlying", isFlying);
        dragonAnimator.SetBool("isDescending", isDescending);
        dragonAnimator.SetBool("isAscending", isAscending);
        
        Vector3 groundVelo = motor.Velocity;
        groundVelo.y = 0f;
        float animWalkSpeed = isFlying ? 0f : groundVelo.magnitude;
        
        dragonAnimator.SetFloat("WalkSpeed", animWalkSpeed);
        dragonAnimator.SetFloat("FlyInput", movement.y);
        dragonAnimator.SetFloat("FlyX", movement.x);
        
        CheckTargetDistance();

    }

    private void OnEnable()
    {
        takeFlight = InputSystem.actions["Jump"];
        takeFlight.performed += TakeFlight;

        descend = InputSystem.actions["Descend"];
        ascend = InputSystem.actions["Ascend"];

        descend.performed += Descend;
        ascend.performed += Ascend;

        descend.canceled += Descend;
        ascend.canceled += Ascend;

        DragonCombat.EnemiesTargeted += CombatStarted;
    }

    private void OnDisable()
    {
        BreakHarpoon();
        takeFlight.performed -= TakeFlight;
        descend.performed -= Descend;
        ascend.performed -= Ascend;

        descend.canceled -= Descend;
        ascend.canceled -= Ascend;

        DragonCombat.EnemiesTargeted -= CombatStarted;
    }
    
    private void CombatStarted(bool state)
    {
        inCombat = state;
    }

    private void TakeFlight(InputAction.CallbackContext context)
    {
        if (isBeingRidden && !isFlying && !takeoffInProgress)
        {
            // Lock movement before the animation starts.
            takeoffInProgress = true;
            launchImpulseApplied = false;
            movement = Vector2.zero;
            stopMovement = true;
            dragonAnimator.Play("StartFly");
        }
    }

    private void Descend(InputAction.CallbackContext context)
    {
        if (context.performed)
            isDescending = true;
        else if (context.canceled)
            isDescending = false;
    }

    private void Ascend(InputAction.CallbackContext context)
    {
        if (context.performed)
            isAscending = true;
        else if (context.canceled)
            isAscending = false;
    }

    private void RotateBody(float pitch, float roll, float deltaTime)
    {
        float sharpness;

        if (pitch == 0 && roll == 0)
            sharpness = bodyResetSharpness;
        else
            sharpness = bodyRotationSharpness;

        Quaternion targetRotation = Quaternion.Euler(pitch, 0, roll);

        dragonBody.localRotation = Quaternion.Slerp(
            dragonBody.localRotation,
            targetRotation,
            sharpness * deltaTime
        );
    }

    public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
    {
        // Keep the takeoff heading until the launch sequence finishes.
        if (takeoffInProgress)
            return;
        if (isFlying)
        {
            float turnInput = movement.x;

            if (inCombat && combatTarget != null)
            {
                Vector3 targetForward =
                    combatTarget.position - transform.position;

                targetForward.y = 0;
                targetForward.Normalize();

                if (targetForward.sqrMagnitude > 0.001f)
                {
                    Quaternion combatRotation =
                        Quaternion.LookRotation(
                            targetForward,
                            motor.CharacterUp
                        );

                    currentRotation = combatRotation;
                }
            }
            else
            {
                Quaternion yawRotation =
                    Quaternion.AngleAxis(
                        turnInput * flyingRotationSpeed * deltaTime,
                        motor.CharacterUp
                    );

                currentRotation = yawRotation * currentRotation;
            }

            float targetRoll = Mathf.Clamp(
                turnInput * rollAngle.y,
                rollAngle.x,
                rollAngle.y
            );

            float verticalMovement;

            if (isAscending)
                verticalMovement = 1;
            else if (isDescending)
                verticalMovement = -1;
            else
                verticalMovement = 0;

            float targetPitch = Mathf.Clamp(
                verticalMovement * pitchAngle.y,
                pitchAngle.x,
                pitchAngle.y
            );

            RotateBody(-targetPitch, -targetRoll, deltaTime);
            return;
        }

        Vector3 cameraForward = camera.transform.forward;
        Vector3 cameraRight = camera.transform.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 moveDirection =
            cameraForward * movement.y +
            cameraRight * movement.x;

        if (moveDirection.sqrMagnitude < 0.1f)
            return;

        moveDirection.Normalize();

        Quaternion targetRotation =
            Quaternion.LookRotation(
                moveDirection,
                motor.CharacterUp
            );

        currentRotation = Quaternion.Slerp(
            currentRotation,
            targetRotation,
            1f - Mathf.Exp(-rotationSpeed * deltaTime)
        );
    }

    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        // Apply the launch impulse before normal ground or flight movement.
        if (isLaunching)
        {
            motor.ForceUnground();
            motor.SetGroundSolvingActivation(false);
            RotateBody(pitchAngle.y, 0, deltaTime);

            // Do not carry walking velocity into the launch.
            currentVelocity = motor.CharacterUp * (ascendSpeed * 5f);
            movement = Vector2.zero;
            isLaunching = false;
            launchImpulseApplied = true;

            if (camManager != null && flyingCamera != null &&
                camManager.CheckForCamera(flyingCamera.name) &&
                !camManager.CheckifActiveCamera(flyingCamera.name))
            {
                camManager.UpdateCamera(flyingCamera.name);
            }

            return;
        }

        if (takeoffInProgress)
        {
            movement = Vector2.zero;
            if (!launchImpulseApplied)
                currentVelocity = Vector3.zero;
            else
                currentVelocity = Vector3.Project(currentVelocity, motor.CharacterUp);

            // Wait for the launch impulse, flight state and animation unlock.
            if (launchImpulseApplied && isFlying && !stopMovement)
                takeoffInProgress = false;

            return;
        }

        // Keep dragon still while it is not being ridden.
        if (!isBeingRidden && motor.GroundingStatus.IsStableOnGround)
        {
            currentVelocity = Vector3.zero;
            return;
        }

        if (motor.GroundingStatus.IsStableOnGround && !isFlying)
        {
            GroundMovement(ref currentVelocity, deltaTime);
        }
        else if (isFlying)
        {
            
            /*if (camManager.CheckForCamera(flyingCamera.name))
            {
                if (!camManager.CheckifActiveCamera(flyingCamera.name))
                {
                    Debug.Log("Changing Camera.");
                    camManager.UpdateCamera(flyingCamera.name);
                }
            }*/
                
            FlyingMovement(ref currentVelocity, deltaTime);

            // Add a bounded pull without changing flight state or facing.
            if (harpoonSource != null && Time.time < harpoonEndTime && isBeingRidden)
            {
                Vector3 offset = harpoonSource.position - motor.TransientPosition;
                if (offset.magnitude > 3f)
                {
                    float pull = Mathf.Min(harpoonPullSpeed,
                        (offset.magnitude - 3f) / Mathf.Max(deltaTime, 0.001f));
                    currentVelocity += offset.normalized * pull;
                }
                else BreakHarpoon();
            }
            
            if (!inWater && isDescending && IsCloseToGround())
            {
                isFlying = false;
                motor.SetGroundSolvingActivation(true);

                // FIX: Only change camera when mounted.
                if (camManager != null &&
                    groundCamera != null &&
                    camManager.CheckForCamera(groundCamera.name))
                {
                    if (!camManager.CheckifActiveCamera(groundCamera.name))
                    {
                        Debug.Log("Changing Camera");
                        camManager.UpdateCamera(groundCamera.name);
                    }
                }
            }
        }
        else
        {
            currentVelocity -= gravity * deltaTime;
        }

        currentVelocity = RestrictWaterVelocity(currentVelocity);

    }

    public void DragonLaunched(bool yes) => isFlying = yes;

    public void LaunchDragon(bool yes) => isLaunching = yes;

    public void StopMovement(bool context) => stopMovement = context;

    private void FlyingMovement(ref Vector3 currentVelocity, float deltaTime)
    {
        Vector3 moveDirection;
        bool canAscend = true;
        bool canDescend = true;

        if (inCombat && combatTarget != null)
        {
            float radialMovement = movement.y;

            Vector3 radialDirection =
                combatTarget.position - transform.position;

            if (-radialDirection.y > maximumCombatHeight)
                canAscend = false;
            else if (-radialDirection.y < lowestCombatHeight)
                canDescend = false;

            radialDirection.y = 0;

            float distance = radialDirection.magnitude;

            if (distance <= minimumCombatApproach)
                radialMovement = Mathf.Clamp(movement.y, -1f, 0f);
            else if (distance >= maximumCombatApproach && radialMovement < 0f)
            {
                float progress = Mathf.InverseLerp(maximumCombatApproach, disengageDistance, distance);

                radialMovement *= Mathf.Lerp(1f, disengageSpeedMultiplier, progress);

            }

            radialDirection.Normalize();

            Vector3 tangentDirection =
                Vector3.Cross(radialDirection, motor.CharacterUp) * -1f;

            moveDirection =
                tangentDirection * movement.x +
                radialDirection * radialMovement;
        }
        else
        {
            moveDirection =
                (motor.TransientRotation * Vector3.forward) * movement.y +
                (motor.TransientRotation * Vector3.right) * movement.x;
        }

        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

        Vector3 verticalVelocity =
            Vector3.Project(currentVelocity, motor.CharacterUp);

        Vector3 horizontalVelocity =
            currentVelocity - verticalVelocity;

        Vector3 targetHorizontalVelocity = RestrictWaterVelocity(
            moveDirection * flySpeed);

        horizontalVelocity = Vector3.Lerp(
            horizontalVelocity,
            targetHorizontalVelocity,
            1f - Mathf.Exp(-stableFlyingMovementSharpness * deltaTime)
        );

        if (isAscending && canAscend)
        {
            Vector3 targetAscendingVelocity =
                motor.CharacterUp * ascendSpeed;

            verticalVelocity = Vector3.Lerp(
                verticalVelocity,
                targetAscendingVelocity,
                1f - Mathf.Exp(-ascendingMovementSharpness * deltaTime)
            );
        }
        else if (isDescending && canDescend)
        {
            verticalVelocity -=
                motor.CharacterUp * (gravity.magnitude * deltaTime);
        }
        else
        {
            verticalVelocity = Vector3.Lerp(
                verticalVelocity,
                Vector3.zero,
                1f - Mathf.Exp(-stableFlyingMovementSharpness * deltaTime)
            );
        }

        currentVelocity = RestrictWaterVelocity(horizontalVelocity + verticalVelocity);
    }

    private void GroundMovement(ref Vector3 currentVelocity, float deltaTime)
    {
        RotateBody(0, 0, deltaTime);

        float currentVelocityMagnitude = currentVelocity.magnitude;

        Vector3 effectiveGroundNormal =
            motor.GroundingStatus.GroundNormal;

        currentVelocity =
            motor.GetDirectionTangentToSurface(
                currentVelocity,
                effectiveGroundNormal
            ) * currentVelocityMagnitude;

        Vector3 cameraForward = camera.transform.forward;
        Vector3 cameraRight = camera.transform.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 moveDirection =
            cameraForward * movement.y +
            cameraRight * movement.x;

        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        if (movement.sqrMagnitude < 0.01f)
        {
            currentVelocity = Vector3.Lerp(
                currentVelocity,
                Vector3.zero,
                1f - Mathf.Exp(
                    -stableMovementSharpness * 2f * deltaTime
                )
            );

            return;
        }

        Vector3 inputRight =
            Vector3.Cross(moveDirection, motor.CharacterUp);

        Vector3 reorientedInput =
            Vector3.Cross(effectiveGroundNormal, inputRight);

        if (reorientedInput.sqrMagnitude > 0f)
            reorientedInput.Normalize();

        Vector3 targetMovementVelocity =
            reorientedInput * walkSpeed;

        currentVelocity = Vector3.Lerp(
            currentVelocity,
            targetMovementVelocity,
            1f - Mathf.Exp(-stableMovementSharpness * deltaTime)
        );
    }

    private void CheckTargetDistance()
    {
        if(!inCombat || combatTarget == null)
            return;

        Vector3 offset = combatTarget.position - motor.TransientPosition;

        offset.y = 0f;

        if (offset.sqrMagnitude >= disengageDistance * disengageDistance)
            dragonCombat.SetTargetLock(false);
    }

    public void SlowMovement(float speed)
    {
        
        if (inBoundary)
            return;

        Debug.Log("slowing dragon speed.");
        inBoundary = true;

        waterInwardSpeed = Mathf.Max(0f, speed);
        waterEntryDirection = Vector3.ProjectOnPlane(
            motor.Velocity, motor.CharacterUp).normalized;
        if (waterEntryDirection.sqrMagnitude < 0.001f)
        {
            waterEntryDirection = Vector3.ProjectOnPlane(
                motor.TransientRotation * Vector3.forward, motor.CharacterUp).normalized;
        }
        
    }

    public void ResetSpeed()
    {

        if (!Mathf.Approximately(flySpeed, baseFlySpeed))
        {
            flySpeed = baseFlySpeed;
            ascendSpeed = baseAscendSpeed;
        }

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

        if (inWater && !inBoundary)
            return;

        inWater = true;

        waterInwardSpeed = Mathf.Max(0f, inwardSpeed);
        waterEntryDirection = Vector3.ProjectOnPlane(
            motor.Velocity, motor.CharacterUp).normalized;
        if (waterEntryDirection.sqrMagnitude < 0.001f && !isFlying)
            waterEntryDirection = Vector3.ProjectOnPlane(
                transform.forward, motor.CharacterUp).normalized;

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
        if (isFlying && inWater)
        {
            float vertical = Vector3.Dot(velocity, motor.CharacterUp);
            if (vertical < 0f)
                velocity -= motor.CharacterUp * vertical;
        }

        Debug.Log("Boundary velocity should be: " + velocity);
        
        return velocity;
    }

    public void FinishSummon()
    {
        takeoffInProgress = false;
        launchImpulseApplied = false;
        stopMovement = false;
        movement = Vector2.zero;
        isFlying = false;
        isLaunching = false;
        isAscending = false;
        isDescending = false;

        motor.SetGroundSolvingActivation(true);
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
        Collider hitCollider,
        Vector3 hitNormal,
        Vector3 hitPoint,
        ref HitStabilityReport hitStabilityReport)
    {
    }

    public void OnMovementHit(
        Collider hitCollider,
        Vector3 hitNormal,
        Vector3 hitPoint,
        ref HitStabilityReport hitStabilityReport)
    {
    }

    public void ProcessHitStabilityReport(
        Collider hitCollider,
        Vector3 hitNormal,
        Vector3 hitPoint,
        Vector3 atCharacterPosition,
        Quaternion atCharacterRotation,
        ref HitStabilityReport hitStabilityReport)
    {
    }

    public void OnDiscreteCollisionDetected(Collider hitCollider) { }

    private bool IsCloseToGround()
    {
        RaycastHit closestHit;

        int hitCount = motor.CharacterSweep(
            motor.TransientPosition,
            motor.TransientRotation,
            -motor.CharacterUp,
            landingDetectionDistance,
            out closestHit,
            landingHits,
            motor.CollidableLayers,
            QueryTriggerInteraction.Ignore
        );

        return hitCount > 0;
    }
}

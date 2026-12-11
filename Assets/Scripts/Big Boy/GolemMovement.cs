
using System.Collections.Generic;
using KinematicCharacterController;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(KinematicCharacterMotor))]
public class GolemMovement : MonoBehaviour, ICharacterController
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float movementSharpness = 15f;
    [SerializeField] private float rotationSharpness = 8f;
    [SerializeField] private float gravity = 30f;

    private KinematicCharacterMotor motor;

    private Vector3 moveDirection;
    private Vector3 smoothedSeparation;
    private Vector3 separationVelocity;

    private GolemMovementState state = GolemMovementState.Idle;
    private Vector3 targetPosition;
    private bool lockRotation;

    [SerializeField] private Animator anim;

    public float NormalizedSpeed =>
        moveSpeed > 0f
        ? new Vector3(
            motor.Velocity.x,
            0f,
            motor.Velocity.z
        ).magnitude / moveSpeed
        : 0f;

    [HideInInspector] public bool movementStopped;
    [HideInInspector] public bool rotationStopped;

    private void Awake()
    {
        motor = GetComponent<KinematicCharacterMotor>();
        motor.CharacterController = this;
        
    }

    public void SetMovementState(GolemMovementState newState)
    {
        
        if(state == newState)
            return;
        
        state = newState;
        rotationStopped = false;
        movementStopped = false;
        
        anim.SetBool("moving", false);
    }

    public void SetTargetPosition(Vector3 position) => targetPosition = position;

    public void LockRotation(bool locked) => lockRotation = locked;
    
    public void UpdateRotation( ref Quaternion currentRotation, float deltaTime)
    {

        if(lockRotation)
            return;
        
        if (state != GolemMovementState.FaceTarget && state != GolemMovementState.FacePosition)
            return;
        
        Vector3 targetForward = targetPosition - this.transform.position;

        targetForward.y = 0;

        if (targetForward.sqrMagnitude < 0.001f)
        {
            rotationStopped = true;
            return;
        }
        
        targetForward.Normalize();
        
        Quaternion rotation = Quaternion.LookRotation(targetForward, motor.CharacterUp);

        currentRotation = Quaternion.Slerp(
            currentRotation,
            rotation,
            1f - Mathf.Exp(-rotationSharpness * deltaTime));

        rotationStopped = Quaternion.Angle(currentRotation, rotation) <= 2f;
        
        anim.SetBool("moving", !rotationStopped);
    }
    
    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
    {

        if (state != GolemMovementState.MoveToPosition)
        {

            if (motor.GroundingStatus.IsStableOnGround)
            {
                currentVelocity = Vector3.Lerp(currentVelocity, Vector3.zero,
                    1f - Mathf.Exp(-movementSharpness * deltaTime));
            }
            else
            {
                currentVelocity -= gravity * deltaTime * motor.CharacterUp;
            }

            return;
        }
        
        Vector3 direction = targetPosition - this.transform.position;

        direction = Vector3.ProjectOnPlane(direction, motor.CharacterUp);

        if (direction.sqrMagnitude < 0.01f)
        {
            currentVelocity = Vector3.zero;
            movementStopped = true;
            anim.SetBool("moving", false);
            return;
        }
        
        if (movementStopped)
            movementStopped = false;
        
        anim.SetBool("moving", true);
        
        Vector3 target = direction.normalized * moveSpeed;

        if (motor.GroundingStatus.IsStableOnGround)
        {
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
            currentVelocity.y -= gravity * deltaTime;
        }
        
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

public enum GolemMovementState
{
    Idle,
    FaceTarget,
    FacePosition,
    Scanning,
    MoveToPosition
}
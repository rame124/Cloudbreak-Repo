using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RangedAttack : GAction
{

    private bool attackStarted;
    private bool ready;

    [SerializeField] private Transform rangedProjectile;
    [SerializeField] private Transform rangedProjectileParent;
    private Rigidbody projectileRB;

    [SerializeField] private float throwSpeed;
    private BoulderCollisionDetection collisionDetection;
    
    // Define Preconditions and Effects in Awake()
    void Awake()
    {
        
        base.Awake();
        
        projectileRB = rangedProjectile.GetComponent<Rigidbody>();
        
        // Example:
        // AddPrecondition("someState", true);
        // AddEffect("someOtherState", true);
        AddPrecondition("inThrowingRange", true);
        AddPrecondition("playerVisible", true);
        AddPrecondition("inMeleeRange", false);
        AddEffect("attackPlayer", true);
        collisionDetection = rangedProjectile.GetComponent<BoulderCollisionDetection>();
    }

    public override bool IsAchievable(GameObject agent)
    {
        // Set target dynamically, e.g.:
        // target = GameObject.FindWithTag("Player");
        if (Time.time < lastActionTime + actionCooldown)
            return false;
        
        target = golemSee.player.gameObject;
        return target != null;
    }

    public override bool Perform(GameObject agent)
    {
        
        // Implement the action logic here.
        // Return false when action is complete.
        if (!attackStarted)
        {
            projectileRB.linearVelocity = Vector3.zero;
            projectileRB.angularVelocity = Vector3.zero;
            projectileRB.isKinematic = true;
            
            rangedProjectile.SetParent(rangedProjectileParent);
            rangedProjectile.localPosition = Vector3.zero;
            rangedProjectile.localRotation = rangedProjectile.parent.localRotation;
            rangedProjectile.localScale = Vector3.one;

            collisionDetection.ResetImpact();
            rangedProjectile.gameObject.SetActive(false);
            
            animator.Play(animationHashs[0]);
            lastActionTime = Time.time;
            golemMove.SetTargetPosition(golemSee.PredictPosition(throwSpeed));
            golemMove.SetMovementState(GolemMovementState.FacePosition);
            canInterrupt = false;
            attackStarted = true;
        }

        //implement logic to actually make the rock move towards the player
        Vector3 playerPosition = golemSee.PredictPosition(throwSpeed);
        
        if (animationFinished && !ready)
        {
            animator.Play(animationHashs[1]);

            Vector3 launchVelocity = CalculateThrowVelocity
                (rangedProjectile.position, playerPosition, throwSpeed);

            Vector3 rangedPos = rangedProjectile.position;
            
            rangedProjectile.SetParent(null);
            rangedProjectile.position = rangedPos;
            projectileRB.isKinematic = false;
            projectileRB.AddForce(launchVelocity * projectileRB.mass, ForceMode.Impulse);
            animationFinished = false;
            ready = true;
            return true;
        }

        if (animationFinished && ready)
            return false;
        
        return true;
    }

    public void ObjectPickedUp()
    {
        
        rangedProjectile.gameObject.SetActive(true);
        
    }

    public override void DoReset()
    {
        target = null;
        canInterrupt = true;
        attackStarted = false;
        ready = false;
        animationFinished = false;
    }

    private Vector3 CalculateThrowVelocity(Vector3 start, Vector3 destination, float horizontalSpeed)
    {

        Vector3 displacement = destination - start;

        Vector3 horizontal = Vector3.ProjectOnPlane(displacement, Vector3.up);

        float flightTime = horizontal.magnitude / horizontalSpeed;

        Vector3 gravity = Physics.gravity;

        return (displacement - gravity * (0.5f * flightTime * flightTime)) / flightTime;

    }

}

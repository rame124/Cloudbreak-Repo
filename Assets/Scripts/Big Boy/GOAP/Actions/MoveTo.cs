using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoveTo : GAction
{

    [SerializeField] private Transform[] stopPoints;
    private int currentStopPoint = 0;

    private bool moving;
    private bool turningAround;
    
    // Define Preconditions and Effects in Awake()
    void Awake()
    {
        
        base.Awake();
        // Example:
        // AddPrecondition("someState", true);
        // AddEffect("someOtherState", true);
        AddPrecondition("playerVisible", false);
        AddPrecondition("searchCompleted", true);
        AddEffect("reposition", true);
        AddEffect("searchCompleted", false);

    }

    public override bool IsAchievable(GameObject agent)
    {
        // Set target dynamically, e.g.:
        // target = GameObject.FindWithTag("Player");
        
        if (Time.time < lastActionTime + actionCooldown)
            return false;
        
        return stopPoints.Length != 0;
    }

    public override bool Perform(GameObject agent)
    {
        // Implement the action logic here.
        // Return false when action is complete.
        if (currentStopPoint >= stopPoints.Length)
            currentStopPoint = 0;

        if (!moving)
        {
            canInterrupt = false;
            golemMove.SetTargetPosition(stopPoints[currentStopPoint].position);
            golemMove.SetMovementState(GolemMovementState.FaceTarget);


            if (golemMove.rotationStopped)
            {
                golemMove.SetMovementState(GolemMovementState.MoveToPosition);
                moving = true;
            }

            return true;
        }

        if (golemMove.rotationStopped && turningAround)
        {
            golemMove.SetMovementState(GolemMovementState.Idle);
            
            golemControls.SetSearchCompleted(false);
            currentStopPoint++;
            lastActionTime = Time.time;
            
            return false;
        }

        if (golemMove.movementStopped)
        {
            golemMove.SetTargetPosition(this.transform.position - this.transform.forward);
            golemMove.SetMovementState(GolemMovementState.FacePosition);
            turningAround = true;
        } 
        
        return true;
    }

    public override void DoReset()
    {
        target = null;
        moving = false;
        turningAround = false;
        canInterrupt = true;
    }

}

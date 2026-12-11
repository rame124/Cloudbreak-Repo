using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FindPlayer : GAction
{

    private bool lookedAround;
    
    // Define Preconditions and Effects in Awake()
    void Awake()
    {
        base.Awake();
        // Example:
        // AddPrecondition("someState", true);
        // AddEffect("someOtherState", true);
        AddPrecondition("playerVisible", false);
        AddEffect("searchCompleted", true);
    }

    public override bool IsAchievable(GameObject agent)
    {
        // Set target dynamically, e.g.:
        // target = GameObject.FindWithTag("Player");
        target = golemSee.player.gameObject;
        
        return target != null;
    }

    public override bool Perform(GameObject agent)
    {
        // Implement the action logic here.
        // Return false when action is complete.

        if (!lookedAround)
        {
            Debug.Log($"Looking for {golemSee.lastKnownLocation}");
            golemMove.SetTargetPosition(golemSee.lastKnownLocation);
            golemMove.SetMovementState(GolemMovementState.FacePosition);
            lookedAround = true;

            return true;

        }

        if (golemMove.rotationStopped)
        {
            Debug.Log("looked around.");
            golemControls.SetSearchCompleted(true);
            return false;
        }

        return true;
    }

    public override void DoReset()
    {
        target = null;
        lookedAround = false;
    }

}

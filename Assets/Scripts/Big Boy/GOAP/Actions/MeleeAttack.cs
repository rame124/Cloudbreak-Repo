using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MeleeAttack : GAction
{
    
    private bool attackStarted;
    
    // Define Preconditions and Effects in Awake()
    void Awake()
    {
        base.Awake();
        
        // Example:
        // AddPrecondition("someState", true);
        // AddEffect("someOtherState", true);
        AddPrecondition("inMeleeRange", true);
        AddPrecondition("playerVisible", true);
        AddEffect("attackPlayer", true);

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
        golemMove.SetMovementState(GolemMovementState.Idle);
        if (!attackStarted)
        {
            animator.Play(animationHashs[0]);
            lastActionTime = Time.time;
            canInterrupt = false;
            attackStarted = true;
        }
        
        return !animationFinished;
    }
    
    public override void DoReset()
    {
        target = null;
        //ready = false;
        animationFinished = false;
        canInterrupt = true;
        attackStarted = false;
    }

}

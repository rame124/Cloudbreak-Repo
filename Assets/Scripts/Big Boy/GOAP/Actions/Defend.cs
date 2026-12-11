using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class Defend : GAction
{

    [SerializeField] private float healingPerSecond;
    [SerializeField][Range(0,1)] private float damageReduction;
    [SerializeField] private float maxHealing;
    [SerializeField] private int hitsToBreakDefense;
    [SerializeField] private VisualEffect defenceVfx;

    private bool defending;

    private HealthSystem health;

    private float healthOnEnter;
    private int hitCount = 0;
    
    // Define Preconditions and Effects in Awake()
    void Awake()
    {
        base.Awake();
        // Example:
        // AddPrecondition("someState", true);
        // AddEffect("someOtherState", true);
        AddPrecondition("tooMuchDamage", true);
        AddEffect("isDefending", true);

        health = this.GetComponent<HealthSystem>();
    }

    private void OnEnable()
    {
        health.Hit += HitTracker;
    }

    private void OnDisable()
    {
        health.Hit -= HitTracker;
    }

    private void HitTracker()
    {
        if (defending)
            hitCount++;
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

        if (!defending)
        {

            golemMove.SetMovementState(GolemMovementState.Idle);
            
            animator.Play(animationHashs[0]);
            canInterrupt = false;
            defending = true;
            health.SetDamageReduction(damageReduction);
            healthOnEnter = health.CurrentHealth;
            defenceVfx.Play();

        }

        if (defending)
        {
            
            health.Heal(healingPerSecond * Time.deltaTime);

            if (hitCount >= hitsToBreakDefense)
            {
                animator.Play(animationHashs[1]);
                health.ResetDamageReduction();
                golemControls.HunkerDownFinished();
                return false;
            }
            
        }

        if (health.CurrentHealth >= healthOnEnter + maxHealing)
        {
            
            animator.Play(animationHashs[1]);
            health.ResetDamageReduction();
            golemControls.HunkerDownFinished();
            return false;

        }
        

        return true;
    }

    public override void DoReset()
    {
        target = null;
        defending = false;
        canInterrupt = true;
        hitCount = 0;
    }

}

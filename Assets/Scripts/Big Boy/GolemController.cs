using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(GAgent))]
public class GolemController : MonoBehaviour, IGoap
{

    private GAgent agent;

    private bool playerVisible;
    private bool inMeleeRange;
    private bool inThrowingRange;
    private bool hunkerDown;
    private bool searchCompleted;

    private HealthSystem healthRef;
    private int health;
    private float lastHealth;
    [Tooltip("This will break the health bar into a number of pools that will activate defense mode. \n" +
             "I.E. 4 defense phases will trigger the defense at 800, 600, 400, 200.")]
    [SerializeField] private int defensePhases;

    
    [Header("Attacks and Damage")]
    [Tooltip("These should be set in the following order: Basic Melee Attack; Ranged Attack; Heavy Attack /n" +
             "Additional attacks are not supported.")]
    [SerializeField] private Damage[] damageCausers;
    [SerializeField] private float[] damageAmount;
    
        
    private Dictionary<int, bool> defenseChunks = new Dictionary<int, bool>();
    
    private void Awake()
    {
        healthRef = this.GetComponent<HealthSystem>();
        agent = this.GetComponent<GAgent>();
        lastHealth = healthRef.CurrentHealth;

        float healthChunks = (healthRef.MaxHealth / (defensePhases + 1));

        for (int i = defensePhases; i > 0; i--)
        {
            defenseChunks.Add((int)(healthChunks * i), false);
        }
        
        // setup goals with priority of said goal
        agent.goals.Add(new SubGoal(
            new Dictionary<string, object> {{"attackPlayer", true }}, false), 2);
        agent.goals.Add(new SubGoal(
            new Dictionary<string, object>{{"reposition", true}}, false), 1);
        agent.goals.Add(new SubGoal(
            new Dictionary<string, object> { { "isDefending", true } }, false), 3);
    }

    public Dictionary<string, object> GetWorldState()
    {
        Dictionary<string, object> state = new Dictionary<string, object>
        {
            { "playerVisible", playerVisible },
            { "inMeleeRange", inMeleeRange },
            { "inThrowingRange", inThrowingRange },
            { "tooMuchDamage", hunkerDown},
            { "searchCompleted", searchCompleted}
        };
        
        return state;
    }

    public void SetSearchCompleted(bool value) => searchCompleted = value;
    public void HunkerDownFinished() => hunkerDown = false;

    public void PlayerVisible(bool yes)
    {
        playerVisible = yes;
        agent.RequestReplan();
    }

    public bool IsPlayerVisible() => playerVisible;

    public void InMeleeRange(bool yes) => inMeleeRange = yes;

    public void InThrowingRange(bool yes) => inThrowingRange = yes;

    public void BasicAttack(bool start)
    {
        if (start)
        {
            damageCausers[0].StartAttack(damageAmount[0]);
        }
        else
        {
            damageCausers[0].StopAttack();
        }
    }

    public void RangedAttack(bool start)
    {
        if (start)
        {
            damageCausers[1].StartAttack(damageAmount[1]);
        }
        else
        {
            damageCausers[1].StopAttack();
        }
    }

    public void HeavyAttack(bool start)
    {
        if (start)
        {
            damageCausers[2].StartAttack(damageAmount[2]);
        }
        else
        {
            damageCausers[2].StopAttack();
        }
    }
    
    private void OnEnable()
    {
        healthRef.OnHealthChanged += DamageThresholdCheck;
    }

    private void OnDisable()
    {
        healthRef.OnHealthChanged -= DamageThresholdCheck;
    }

    

    private void DamageThresholdCheck(float currentHealth, float maxHealth)
    {

        health = (int)currentHealth;

        if (currentHealth > lastHealth || currentHealth <= 0f)
        {
            lastHealth = currentHealth;
            return;
        }
        
        lastHealth = currentHealth;

        KeyValuePair<int, bool> defenseTrigger = new KeyValuePair<int, bool>(0, false);

        foreach (KeyValuePair<int, bool> kvp in defenseChunks)
        {
            Debug.Log(kvp);
            if (!kvp.Value)
            {
                defenseTrigger = kvp;
                break;
            }
        }

        if (health <= defenseTrigger.Key)
        {
            Debug.Log("Starting to defend.");
            hunkerDown = true;
            agent.RequestReplan();
            defenseChunks[defenseTrigger.Key] = true;
        }

        if (health <= 0)
        {
            
            GameStateManager.Instance.SetState(GameState.CreditTransition);
            
        }
        
        
    }

    public void PlanFailed(SubGoal failedGoal)
    {
        //
    }

    public void PlanFound(SubGoal goal, Queue<GAction> actions)
    {
        //throw new System.NotImplementedException();
    }

    public void ActionsFinished(SubGoal completedGoal)
    {
        //
    }

    public void PlanAborted(GAction aborter, SubGoal fromGoal)
    {
        agent.RequestReplan();
    }
}

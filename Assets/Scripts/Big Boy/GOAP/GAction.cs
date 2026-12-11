using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public abstract class GAction : MonoBehaviour
{

    public float cost = 1f;
    
    [SerializeField] protected float actionCooldown;
    protected float lastActionTime;
    
    protected GameObject target;
    protected bool animationFinished;
    protected GolemMovement golemMove;
    protected GolemPerception golemSee;
    protected GolemController golemControls;
    
    [SerializeField] protected Animator animator;
    [Tooltip("Enter the name of each animation this action should interact with.")]
    [SerializeField] protected List<string> animations = new List<string>();
    protected List<int> animationHashs = new List<int>();

    protected Dictionary<string, object> preconditions = new Dictionary<string, object>();
    protected Dictionary<string, object> effects = new Dictionary<string, object>();

    public void AddPrecondition(string key, object value) => preconditions[key] = value;
    public void AddEffect(string key, object value) => effects[key] = value;

    protected void Awake()
    {
        lastActionTime = Time.time - actionCooldown;
        
        golemMove = this.GetComponent<GolemMovement>();
        golemSee = this.GetComponent<GolemPerception>();
        golemControls = this.GetComponent<GolemController>();
        
        foreach (string animName in animations)
        {
            animationHashs.Add(Animator.StringToHash(animName));
        }
    }

    public Dictionary<string, object> Preconditions => preconditions;
    public Dictionary<string, object> Effects => effects;

    public abstract bool IsAchievable(GameObject agent);
    public abstract bool Perform(GameObject agent);
    public abstract void DoReset();
    public bool canInterrupt;
    
    public void AnimationFinished(bool anim) => animationFinished = anim;


}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Random = UnityEngine.Random; 

public class ScriptedBoss : MonoBehaviour
{
    private BossState currentState;
    
    public UnityEvent bossDefeated;
    
    [Header("Times")]
    private float BossFightTime = 120f;
    private float CenterAttackTime = 10f;
    private float LaserAttackTime = 8f;
    private float TimeTillSummon = 58f;
    private float SummonTime = 18f;

    [Header("Info")] 
    [SerializeField] private Transform player;
    [SerializeField] private Transform center;
    [SerializeField] private float playerDistanceToTP;
    [SerializeField] private float turnSpeed;
    private bool currentlyAttacking = false;
    [SerializeField] private GameObject golem;

    private float nextSummonTime;
    private bool isEnded;
    //[SerializeField] private Transform teleportPoints;
    
    [Header("Timer")]
    private float fightTimer;
    private float attackTimer;
    private float summonTimer;
    
    
    [Header("Attacks")]
    [SerializeField] CenterAttack golemSummonAttack;
    [SerializeField] List<CenterAttack> centerAttacks;
    [SerializeField] List<BossAttack> laserAttacks;
    
    [Header("Misc")]
    [SerializeField] private GameStateTrigger stateTrigger;
    private bool verseSung;

    public enum BossState
    {
        CenterAttack, LaserAttack, GolemSummon, End 
    }
    

    private void OnEnable()
    {
        transform.position = center.position;
        currentState = BossState.GolemSummon;
        
        BGMusicManager.Instance.PlayTrack(3, false);
        
        fightTimer = 0;
        summonTimer = 0;
        attackTimer = 0;
        nextSummonTime = TimeTillSummon;
        DragonManager.Instance.SetNoFlight(true);
        isEnded = false;
    }

    private void Update()
    {
        if (player != null)
        {
            Vector3 direction = player.position - transform.position;
            direction.y = 0f;
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, 
                    targetRotation, 
                    turnSpeed * Time.deltaTime
                );
            }
        }
        
        

        fightTimer += Time.deltaTime;
        if (fightTimer > BossFightTime)
        {
            SetState(BossState.End);
        } else if (currentState != BossState.GolemSummon && fightTimer > nextSummonTime)
        {
            nextSummonTime += TimeTillSummon;
            SetState(BossState.GolemSummon);
        }
        


        switch (currentState)
        {
            case BossState.End:
                if (isEnded) break;
                Debug.Log("End");
                isEnded = true;
                bossDefeated.Invoke();
                DragonManager.Instance.SetNoFlight(false);
                golem.SetActive(true);
                
                stateTrigger.ManualStateUpdate();
                //something something colliders
                //some vfx prolly
                Destroy(gameObject, 10f);
                
                break;
            case BossState.GolemSummon:
                if (!currentlyAttacking)
                {
                    Debug.Log("Golem Summon");
                    currentlyAttacking = true;
                    summonTimer = 0;
                        
                    transform.position = center.position;
                    
                    golemSummonAttack.Attack(transform, player);
                        
                } else if (currentlyAttacking)
                {
                    if (summonTimer > SummonTime)
                    {
                        currentlyAttacking = false;
                        attackTimer = 0;
                        summonTimer = 0;
                        NextAttackState();
                    }
                }

                if (!verseSung)
                {
                    verseSung = true;
                    DialogueHandler.Instance.QueueLines(4);
                    DialogueHandler.Instance.NextLine();
                }
                summonTimer += Time.deltaTime;
                break;
            case BossState.CenterAttack:
                
                if (!currentlyAttacking)
                {
                    Debug.Log("CenterAttack");
                    currentlyAttacking = true;
                    attackTimer = 0;
                        
                    transform.position = center.position;
                        
                    BossAttack randomAttack = centerAttacks[Random.Range(0, centerAttacks.Count)];
                    randomAttack.Attack(transform, player);
                        
                } else if (currentlyAttacking)
                {
                    attackTimer += Time.deltaTime;
                    if (attackTimer > CenterAttackTime)
                    {
                        currentlyAttacking = false;
                        attackTimer = 0;
                        NextAttackState();
                    }
                }
                    
                break;
            case BossState.LaserAttack:
                
                // tp to tp spot?
                
                if (!currentlyAttacking)
                {
                    Debug.Log("LaserAttack");
                    currentlyAttacking = true;
                    attackTimer = 0;
                        
                    transform.position = center.position;
                        
                    BossAttack randomAttack = laserAttacks[Random.Range(0, laserAttacks.Count)];
                    randomAttack.Attack(transform, player);
                        
                } else if (currentlyAttacking)
                {
                    attackTimer += Time.deltaTime;
                    if (attackTimer > LaserAttackTime)
                    {
                        currentlyAttacking = false;
                        attackTimer = 0;
                        NextAttackState();
                    }
                }
                break;
        }
        

        
    }

    private void SetState(BossState state)
    {
        if (currentState == state) return;
        currentState = state;
        currentlyAttacking = false;
        attackTimer = 0f;
        summonTimer = 0f;
        
        if(state != BossState.GolemSummon)
            verseSung = false;

    }

    private void NextAttackState()
    {
        if ((player.position - transform.position).magnitude > playerDistanceToTP)
        {
            SetState(BossState.LaserAttack);
        }
        else
        {
            SetState(BossState.CenterAttack);
        }
    }

    
}

using System;
using UnityEngine;

// Stores information that the enemy AI needs to make decisions.
public class EnemyBlackboard : MonoBehaviour
{
    [Header("Target")]

    // The player that this enemy is currently following or fighting.
    public Transform target;


    [Header("Target Information")]

    // The current distance between the enemy and the player.
    public float distanceToTarget;

    // True when the player is within the enemy's engagement distance.
    public bool targetInRange;


    [Header("Combat Information")]

    // True when this enemy can attack or has permission to attack.
    public bool canAttack;

    // True while the enemy is preparing or performing an attack.
    public bool isAttacking;

    private void OnEnable()
    {
        ActivePlayerTracker.playerActive += UpdateActivePlayer;
    }

    private void OnDisable()
    {
        ActivePlayerTracker.playerActive -= UpdateActivePlayer;
        
    }

    private void UpdateActivePlayer(Transform obj)
    {
        target = obj;
    }
}
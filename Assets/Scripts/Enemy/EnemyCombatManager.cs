
using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemyCombatManager : MonoBehaviour
{

    public static EnemyCombatManager Instance;
    
    [Header("Combat Settings")]

    [Tooltip("Maximum number of enemies allowed to approach or attack at once.")]
    [SerializeField] private int maxAttackers = 4;

    [Header("Attacker Switching")]

    [Tooltip("Distance an attacker must exceed before it can give up its slot.")]
    [SerializeField] private float switchDistance = 4.5f;

    [Tooltip("Maximum distance for a nearby enemy to qualify as a replacement.")]
    [SerializeField] private float nearbyEnemyDistance = 3.2f;

    [Tooltip("How much closer a replacement must be than the current attacker.")]
    [SerializeField] private float minimumDistanceDifference = 1.5f;

    [Header("Attack Priority")]

    [Tooltip("Maximum distance for an enemy to request an attack slot through priority.")]
    [SerializeField] private float closeEnemyPriorityDistance = 4f;

    [Tooltip("Distance beyond which an attacker may be replaced by a nearby enemy.")]
    [SerializeField] private float farAttackerDistance = 4.5f;

    [Tooltip("Distance at which a high-priority enemy can reserve an available attack slot.")]
    [SerializeField] private float priorityReservationDistance = 5.5f;

    [Tooltip("Minimum time between attack slot transfers. Prevents enemies from constantly swapping.")]
    [SerializeField] private float switchCooldown = 1f;

    private readonly HashSet<EnemyAI> attackers =
        new HashSet<EnemyAI>();

    private readonly HashSet<EnemyAI> allEnemies =
        new HashSet<EnemyAI>();

    private float lastSwitchTime = -100f;

    private void Awake()
    {
        Instance = this;
    }

    public void RegisterEnemy(EnemyAI enemy)
    {
        if (enemy != null)
            allEnemies.Add(enemy);
    }

    public void UnregisterEnemy(EnemyAI enemy)
    {
        if (enemy == null)
            return;

        allEnemies.Remove(enemy);
        attackers.Remove(enemy);
    }

    public bool CanAttack(EnemyAI enemy)
    {
        if (enemy == null)
            return false;

        if (attackers.Contains(enemy))
            return true;

        return HasAvailableSlot(enemy);
    }

    public bool TryStartAttacking(EnemyAI enemy)
    {
        if (enemy == null || !enemy.CanReceiveAttackSlot)
            return false;

        if (attackers.Contains(enemy))
            return true;

        if (!HasAvailableSlot(enemy))
            return false;

        attackers.Add(enemy);
        return true;
    }

    // Reserve enough free slots for higher-priority enemies
    // that are already close enough to join the fight.
    private bool HasAvailableSlot(EnemyAI enemy)
    {
        if (attackers.Count >= maxAttackers)
            return false;

        int reservedSlots = 0;

        foreach (EnemyAI other in allEnemies)
        {
            if (other == null ||
                other == enemy ||
                attackers.Contains(other))
            {
                continue;
            }

            if (!other.CanReceiveAttackSlot)
                continue;

            if (other.AttackPriority <= enemy.AttackPriority)
                continue;

            if (other.DistanceToTarget >
                priorityReservationDistance)
            {
                continue;
            }

            reservedSlots++;
        }

        int freeSlots = maxAttackers - attackers.Count;

        return freeSlots > reservedSlots;
    }

    public void StopAttacking(EnemyAI enemy)
    {
        if (enemy != null)
            attackers.Remove(enemy);
    }

    public bool IsAttacker(EnemyAI enemy)
    {
        return enemy != null && attackers.Contains(enemy);
    }

    private bool CanSwitch()
    {
        return Time.time >= lastSwitchTime + switchCooldown;
    }

    private void TransferSlot(EnemyAI oldEnemy, EnemyAI newEnemy)
    {
        // The slot is transferred directly so the number of
        // attackers never exceeds the configured limit.
        attackers.Remove(oldEnemy);
        attackers.Add(newEnemy);

        lastSwitchTime = Time.time;
    }

    public bool TrySwitchAttacker(
        EnemyAI currentEnemy,
        float currentDistance)
    {
        if (currentEnemy == null ||
            !attackers.Contains(currentEnemy) ||
            currentEnemy.IsCommittedToAttack ||
            currentDistance < switchDistance ||
            !CanSwitch())
        {
            return false;
        }

        EnemyAI closestEnemy = null;
        float closestDistance = nearbyEnemyDistance;

        foreach (EnemyAI enemy in allEnemies)
        {
            if (enemy == null ||
                enemy == currentEnemy ||
                attackers.Contains(enemy) ||
                !enemy.CanReceiveAttackSlot)
            {
                continue;
            }

            // A normal enemy cannot push a large enemy
            // out of its attack slot just by being closer.
            if (enemy.AttackPriority < currentEnemy.AttackPriority)
                continue;

            float distance = enemy.DistanceToTarget;

            if (distance < closestDistance &&
                currentDistance - distance >=
                minimumDistanceDifference)
            {
                closestDistance = distance;
                closestEnemy = enemy;
            }
        }

        if (closestEnemy == null)
            return false;

        TransferSlot(currentEnemy, closestEnemy);
        return true;
    }

    public bool TryGetAttackPriority(EnemyAI enemy)
    {
        if (enemy == null || !enemy.CanReceiveAttackSlot)
            return false;

        if (attackers.Contains(enemy))
            return true;

        if (enemy.DistanceToTarget > closeEnemyPriorityDistance)
            return false;

        if (!CanSwitch())
            return false;

        EnemyAI replacement = null;

        foreach (EnemyAI attacker in attackers)
        {
            if (attacker == null ||
                attacker.IsCommittedToAttack)
            {
                continue;
            }

            // Prefer replacing lower-priority enemies.
            if (attacker.AttackPriority < enemy.AttackPriority)
            {
                if (replacement == null ||
                    attacker.AttackPriority <
                    replacement.AttackPriority ||
                    (attacker.AttackPriority ==
                     replacement.AttackPriority &&
                     attacker.DistanceToTarget >
                     replacement.DistanceToTarget))
                {
                    replacement = attacker;
                }

                continue;
            }

            // Equal-priority enemies can still use the old
            // distance-based switching behavior.
            if (attacker.AttackPriority == enemy.AttackPriority &&
                attacker.DistanceToTarget > farAttackerDistance &&
                attacker.DistanceToTarget >
                enemy.DistanceToTarget +
                minimumDistanceDifference)
            {
                if (replacement == null ||
                    (replacement.AttackPriority ==
                     enemy.AttackPriority &&
                     attacker.DistanceToTarget >
                     replacement.DistanceToTarget))
                {
                    replacement = attacker;
                }
            }
        }

        if (replacement == null)
            return false;

        TransferSlot(replacement, enemy);
        return true;
    }

    private void OnDisable()
    {
        attackers.Clear();
        allEnemies.Clear();
    }
    
    public int NumberOfEnemies() => allEnemies.Count;
}

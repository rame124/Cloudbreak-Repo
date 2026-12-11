
using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Damage : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HealthSystem owner;

    [Header("Hit Detection")]
    [SerializeField] private float hitRadius = 0.5f;
    
    [Header("Damage Reduction Bypass")]
    [SerializeField] private bool bypassDamageReduction;
    
    [Space(15)]
    [SerializeField] private bool isFire;

    private Collider hitbox;
    private float damage;
    private bool isAttacking;

    private HashSet<HealthSystem> enemiesHit =
        new HashSet<HealthSystem>();

    private void OnEnable()
    {
        hitbox = GetComponent<Collider>();

        hitbox.isTrigger = true;
        hitbox.enabled = false;

        if (owner == null)
            owner = GetComponentInParent<HealthSystem>();

        if (owner == null)
            Debug.LogError(name + ": No HealthSystem owner assigned!");
    }

    public void StartAttack(float amount)
    {
        if (owner == null)
        {
            Debug.LogError(name + ": Sword has no owner!");
            return;
        }

        if (owner.IsDead)
            return;

        damage = amount;
        isAttacking = true;

        enemiesHit.Clear();
        
        Debug.Log(hitbox.gameObject.name + " is starting attack.");
        hitbox.enabled = true;

        Debug.Log(owner.name + " started attack.");
    }

    public void StopAttack()
    {
        isAttacking = false;

        if (hitbox != null)
            hitbox.enabled = false;
    }

    private void Update()
    {
        if (!isAttacking)
            return;

        Collider[] colliders = Physics.OverlapSphere(
            transform.position,
            hitRadius,
            ~0,
            QueryTriggerInteraction.Collide
        );

        foreach (Collider other in colliders)
        {
            TryDamage(other);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryDamage(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryDamage(other);
    }

    private void TryDamage(Collider other)
    {
        if (!isAttacking || owner == null || owner.IsDead)
            return;

        // Find HealthSystem on the object or its parent.
        HealthSystem target =
            other.GetComponent<HealthSystem>();

        if (target == null)
            return;

        // Don't hit yourself.
        if (target == owner)
            return;

        // Don't hit dead enemies or the same target twice.
        if (target.IsDead || enemiesHit.Contains(target))
            return;

        bool playerAttacking =
            owner.CompareTag("Player") &&
            target.CompareTag("Enemy");

        bool enemyAttacking =
            owner.CompareTag("Enemy") &&
            target.CompareTag("Player");

        if (!playerAttacking && !enemyAttacking)
        {
            Debug.LogWarning(
                "Damage blocked. Owner: " + owner.name +
                " Tag: " + owner.tag +
                " | Target: " + target.name +
                " Tag: " + target.tag
            );

            return;
        }

        enemiesHit.Add(target);

        Debug.Log(
            owner.name + " hit " +
            target.name + " for " + damage
        );

        target.TakeDamage(damage, bypassDamageReduction, isFire);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}




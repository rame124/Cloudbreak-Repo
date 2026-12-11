using UnityEngine;


using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class OtherDamage : MonoBehaviour
{
    [SerializeField] private float damage = 1f;
    [SerializeField] private string targetTag = "Player";
    [SerializeField] private bool bypassDamageReduction;

    private readonly HashSet<HealthSystem> targetsHit = new HashSet<HealthSystem>();

    private void Awake()
    {
        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            col.isTrigger = true;
        }
    }

    private void OnEnable()
    {
        targetsHit.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        HealthSystem target = other.GetComponentInParent<HealthSystem>();
        if (target == null || target.IsDead || targetsHit.Contains(target))
            return;

        if (other.CompareTag(targetTag) || target.CompareTag(targetTag))
        {
            targetsHit.Add(target);
            target.TakeDamage(damage, bypassDamageReduction, false);
        }
    }

}



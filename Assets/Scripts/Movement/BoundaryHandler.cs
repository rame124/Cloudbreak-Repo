using System;
using System.Collections.Generic;
using UnityEngine;

public class BoundaryHandler : MonoBehaviour
{

    [SerializeField, Min(0f)] private float inwardSpeed = 0f;
    
    private int inCollider;
    private Collider activeCollider;
    private CharacterMovement character;
    private DragonMovement dragon;
    public bool InBoundary => inCollider > 0;
    
    [SerializeField] private DialogueHandler dialogue;

    private void OnTriggerEnter(Collider other)
    {
        if (InBoundary)
        {
            if (other == activeCollider)
                inCollider++;

            return;
        }

        if (DragonMovement.IsBeingRidden)
        {
            DragonMovement candidate;
            other.TryGetComponent<DragonMovement>(out candidate);
            
            if (candidate == null || !candidate.isActiveAndEnabled ||
                other != candidate.GetComponent<CapsuleCollider>())
                return;

            dragon = candidate;

        }
        else
        {
            CharacterMovement candidate;
            other.TryGetComponent<CharacterMovement>(out candidate);
            if (candidate == null || !candidate.isActiveAndEnabled ||
                other != candidate.GetComponent<CapsuleCollider>())
                return;

            character = candidate;
        }

        activeCollider = other;
        inCollider = 1;

        if (character != null)
            character.SlowMovement(inwardSpeed);
        else if (dragon != null)
            dragon.SlowMovement(inwardSpeed);

        dialogue.PlayBoundaryDialogue();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!InBoundary || other != activeCollider)
            return;

        inCollider--;
        if(inCollider == 0)
            ClearBoundary();
            
    }

    private void LateUpdate()
    {
        if(InBoundary && (activeCollider == null || !activeCollider.enabled ||
                       !activeCollider.gameObject.activeInHierarchy ||
                       (character != null && !character.isActiveAndEnabled)||
                       (dragon != null && !dragon.isActiveAndEnabled)))
            ClearBoundary();
    }

    private void ClearBoundary()
    {
        if(character != null)
            character.ResetSpeed();
        if(dragon != null)
            dragon.ResetSpeed();

        character = null;
        dragon = null;
        activeCollider = null;
        inCollider = 0;
        dialogue.CloseDialogue();
    }

}

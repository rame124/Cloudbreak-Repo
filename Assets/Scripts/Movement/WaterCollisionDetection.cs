using System;
using System.Collections.Generic;
using UnityEngine;

public class WaterCollisionDetection : MonoBehaviour
{

    [SerializeField, Min(0f)] private float inwardSpeed = 0f;
    
    private int inCollider;
    private Collider activeCollider;
    private CharacterMovement character;
    private DragonMovement dragon;
    public bool InWater => inCollider > 0;
    
    [SerializeField] private DialogueHandler dialogue;

    private void OnTriggerEnter(Collider other)
    {
        if (InWater)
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
            character.EnterWater(inwardSpeed);
        else if (dragon != null)
            dragon.EnterWater(inwardSpeed);

        dialogue.PlayWaterDialogue();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!InWater || other != activeCollider)
            return;

        inCollider--;
        if(inCollider == 0)
            ClearWater();
            
    }

    private void LateUpdate()
    {
        if(InWater && (activeCollider == null || !activeCollider.enabled ||
                       !activeCollider.gameObject.activeInHierarchy ||
                       (character != null && !character.isActiveAndEnabled)||
                       (dragon != null && !dragon.isActiveAndEnabled)))
            ClearWater();
    }

    private void ClearWater()
    {
        if(character != null)
            character.ExitWater();
        if(dragon != null)
            dragon.ExitWater();

        character = null;
        dragon = null;
        activeCollider = null;
        inCollider = 0;
        dialogue.CloseDialogue();
    }

}

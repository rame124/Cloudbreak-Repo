using System.Collections;
using System.Collections.Generic;
using KinematicCharacterController;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class GolemVFX : MonoBehaviour
{
    [Header("VFX")]
    [SerializeField] private VisualEffect normalAttack;
    [SerializeField] private VisualEffect heavyAttack;
    [SerializeField] private VisualEffect throwPickup;

    //[Header("Animation")]
    //[SerializeField] private Animator anim;

    private void golem_normalAttack()
    {
        normalAttack.Play();
    }

    private void golem_heavyAttack()
    {
        heavyAttack.Play();
    }

    private void golem_throwPickup()
    {
        throwPickup.Play();
    }
    
}

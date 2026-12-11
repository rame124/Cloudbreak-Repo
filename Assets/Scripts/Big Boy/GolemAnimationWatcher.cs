using UnityEngine;
using UnityEngine.Events;

public class GolemAnimationWatcher : MonoBehaviour
{

    public UnityEvent actionMonitor;

    public UnityEvent meleeAttack;
    public UnityEvent rangedAttack;
    public UnityEvent heavyAttack;

    public UnityEvent projectileGrabbed;
    public UnityEvent startHeavyVFX;
    
    public void ActionFinished() => actionMonitor.Invoke();

    public void MeleeAttack() => meleeAttack.Invoke();
    public void RangedAttack() => rangedAttack.Invoke();
    public void HeavyAttack() => heavyAttack.Invoke();
    public void ProjectileGrabbed() => projectileGrabbed.Invoke();
    public void StartHeavyVFX() => startHeavyVFX.Invoke();

}

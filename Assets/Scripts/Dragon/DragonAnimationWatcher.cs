using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.VFX;

public class DragonAnimationWatcher : MonoBehaviour
{

    public VisualEffect meleeVFX;
    
    public UnityEvent actionMonitor;

    [FormerlySerializedAs("meleeAttack")] public UnityEvent attack;
    public UnityEvent landDragon;
    public UnityEvent startFlight;
    public UnityEvent launchDragon;
    public UnityEvent dragonLaunchVFX;
    
    public void ActionFinished() => actionMonitor.Invoke();

    public void Attack() => attack.Invoke();
    public void LandDragon() => landDragon.Invoke();
    public void LaunchDragon() => launchDragon.Invoke();
    public void StartFlight() => startFlight.Invoke();
    public void DragonLaunchVFX() => dragonLaunchVFX.Invoke();
    public void MeleeVFX() => meleeVFX.Play();
}

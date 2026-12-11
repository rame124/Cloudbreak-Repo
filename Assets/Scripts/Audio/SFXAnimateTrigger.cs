using UnityEngine;
using UnityEngine.Events;

public class SFXAnimateTrigger : MonoBehaviour
{
   public UnityEvent animationTrigger1;
   public UnityEvent animationTrigger2;
   public UnityEvent animationTrigger3;
   public UnityEvent animationTrigger4;
   public void SFXPlay1() => animationTrigger1.Invoke();
   public void SFXPlay2() => animationTrigger2.Invoke();
   public void SFXPlay3() => animationTrigger3.Invoke();
   public void SFXPlay4() => animationTrigger4.Invoke();
}

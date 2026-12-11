using UnityEngine;
using UnityEngine.VFX;

public class MassVFXStart : MonoBehaviour
{
    [SerializeField] private VisualEffect[] vfxs;

    public void PlayVFXs()
    {

        foreach (VisualEffect effect in vfxs)
        {
            effect.Play();
        }
        
    }
}

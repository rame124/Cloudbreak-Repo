using UnityEngine;

public class BoulderCollisionDetection : MonoBehaviour
{
    [SerializeField] private SFXSpawner sfxSpawner;
    [SerializeField] private GameObject boulderImpactSFX;

    private bool hasImpacted;

    private void OnCollisionEnter(Collision collision)
    {
        if (hasImpacted) return;

        hasImpacted = true;
        sfxSpawner.SFXPlay(boulderImpactSFX);
    }

    public void ResetImpact()
    {
        hasImpacted = false;
    }
}
using UnityEngine;

public class DragonLandingTarget : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private GameObject aimingVisual;
    [SerializeField] private GameObject flareVisual;

    public GameObject FlareVisual
    {
        get { return flareVisual; }
    }

    public void ShowAiming()
    {
        if (aimingVisual != null)
            aimingVisual.SetActive(true);

        if (flareVisual != null)
            flareVisual.SetActive(false);
    }

    public void ShowFlare()
    {
        if (aimingVisual != null)
            aimingVisual.SetActive(false);

        if (flareVisual != null)
            flareVisual.SetActive(true);
    }
}
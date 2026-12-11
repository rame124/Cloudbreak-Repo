using UnityEngine;

public class SFXOneShot : MonoBehaviour
{
    [SerializeField] private float timeToLive = 5f;

    void OnEnable()
    {
        Destroy(gameObject, timeToLive);
    }
}
using System;
using UnityEngine;

public class ActivePlayerTracker : MonoBehaviour
{

    public static Action<Transform> playerActive;

    [SerializeField] private Transform player;

    private void OnEnable()
    {
        playerActive?.Invoke(this.transform);
    }

    private void OnDisable()
    {
        DragonMovement dragon;
        if (this.TryGetComponent<DragonMovement>(out dragon) && dragon != null)
        {
            playerActive?.Invoke(player);
        }
    }
}

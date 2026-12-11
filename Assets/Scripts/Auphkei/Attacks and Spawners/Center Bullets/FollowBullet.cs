using System;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

public class FollowBullet : MonoBehaviour
{
    [SerializeField] private float destroyTime;
    [SerializeField] private float bulletSpeed;
    [SerializeField] private float timeTillFollow;
    private float timer;
    private Transform player;
    private void Start()
    {
        Destroy(gameObject, destroyTime);
        
    }
    public void Initialize(Transform playerT)
    {
        player = playerT;
    }

    private void Update()
    {
        if (player == null) return ;
        timer += Time.deltaTime;
        if (timer >= timeTillFollow)
        {
            Vector3 direction = player.position - transform.position;
            direction.Normalize();
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                200 * Time.deltaTime
            );
        }
        transform.Translate(Time.deltaTime *  bulletSpeed * Vector3.forward);
        
        
        
    }
}

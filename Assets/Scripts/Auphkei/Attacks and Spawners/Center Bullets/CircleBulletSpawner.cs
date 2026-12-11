using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class CircleBulletSpawner : MonoBehaviour
{
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private int bulletQuantity;
    [SerializeField] private float bulletStagger;
    [SerializeField] private bool randomizeRotation;
    private float timer;
    private int bulletsSpawned;

    [SerializeField] private bool followsPlayer;
    private Transform playerTransform;

    public void Initialize(Transform player)
    {
        playerTransform = player;
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer > bulletStagger)
        {
            if (randomizeRotation)
            {
                float randomY = Random.Range(0f, 360f);
                transform.rotation = Quaternion.Euler(0f, randomY, 0f);
            }
            foreach (Transform bulletSpawn in transform)
            {
                Vector3 spawnPoint = bulletSpawn.position + (bulletSpawn.forward * 1f);
                GameObject temp = Instantiate(bulletPrefab, spawnPoint, bulletSpawn.rotation);
                if (followsPlayer)
                {
                    temp.GetComponent<FollowBullet>().Initialize(playerTransform);
                }
            }
            bulletsSpawned++;
            timer = 0;
        }

        if (bulletsSpawned > bulletQuantity)
        {
            Destroy(gameObject);
        }
        

    }
}

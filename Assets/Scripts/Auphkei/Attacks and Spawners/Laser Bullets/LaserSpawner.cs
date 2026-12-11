using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class LaserSpawner : MonoBehaviour
{
    [SerializeField] private GameObject laserPrefab;
    [SerializeField] private bool randomizeSpawnRotation;
    [SerializeField] private float destroySpawnerTime;
    [SerializeField] private bool randomizeLaserRotation;
    
    private Quaternion laserSpawnRotation;    
    
    private void Update()
    {
        if (randomizeSpawnRotation)
        {
            float randomY = Random.Range(0f, 360f);
            transform.rotation = Quaternion.Euler(0f, randomY, 0f);
        }
        foreach (Transform laserSpawn in transform)
        {
            
            if (randomizeLaserRotation)
            {
                float randomY = Random.Range(-15f, 15f);
                float randomX = Random.Range(-10f, 10f);
                laserSpawnRotation = Quaternion.Euler(randomX, randomY, 0f);
            }
            else
            {
                laserSpawnRotation = laserSpawn.rotation;
            }
            Instantiate(laserPrefab, laserSpawn.position, laserSpawnRotation);
        }
        
        Destroy(gameObject);

    }
}

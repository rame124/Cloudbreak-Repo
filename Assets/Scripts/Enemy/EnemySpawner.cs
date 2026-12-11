using System;
using KinematicCharacterController;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{

    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("This limits how many enemies can be on the battlefield at the same time.")]
    [SerializeField] private float spawnCap;
    [Tooltip("How often an enemy can be spawned.")]
    [SerializeField] private float spawnRate;
    [Tooltip("This limits how many enemies this factory is allowed to spawn.")]
    [SerializeField] private float maxSpawns;
    
    private float spawnTimer;
    private float spawnCounter;
    
    private EnemyCombatManager combatManager;

    private void Start()
    {
        combatManager = EnemyCombatManager.Instance;
        spawnTimer = Mathf.Infinity;
    }
    
    public void EncounterStart()
    {

        spawnTimer = Time.time;
        spawnCounter = 0;

    }
    
    private void Update()
    {
        
        
        
        if (spawnCounter >= maxSpawns)
        {
            this.enabled = false;
            return;
        }

        if (combatManager.NumberOfEnemies() >= spawnCap)
            return;
        
        if (Time.time > spawnTimer + spawnRate)
        {
            spawnTimer = Time.time;
            GameObject newSpawn = Instantiate(enemyPrefab, this.transform);
            newSpawn.GetComponent<KinematicCharacterMotor>().enabled = false;
            newSpawn.transform.position = this.transform.position;
            newSpawn.GetComponent<KinematicCharacterMotor>().enabled = true;
            spawnCounter++;

        }
    }

    public void SpawnEnemy()
    {
        if (combatManager.NumberOfEnemies() >= spawnCap)
        {
            Debug.Log($"Number of enemies = {combatManager.NumberOfEnemies()}");
            return;
        }

        GameObject newSpawn = Instantiate(enemyPrefab, this.transform);
        newSpawn.GetComponent<KinematicCharacterMotor>().enabled = false;
        newSpawn.transform.position = this.transform.position;
        newSpawn.GetComponent<KinematicCharacterMotor>().enabled = true;
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawCube(this.transform.position, this.transform.localScale);
    }
}

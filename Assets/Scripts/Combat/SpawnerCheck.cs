using System.Linq;
using UnityEngine;

public class SpawnerCheck : MonoBehaviour
{
    [SerializeField] private EnemySpawner[] enemySpawners;
    [SerializeField] private GameStateTrigger combatFinishTrigger;

    private bool spawnersActive;

    private void LateUpdate()
    {

        spawnersActive = SpawnersActive();
        
        Debug.Log(EnemyCombatManager.Instance.NumberOfEnemies());
        
        if (!spawnersActive && EnemyCombatManager.Instance.NumberOfEnemies() == 0)
            combatFinishTrigger.ManualStateUpdate();

        if (GameStateManager.Instance.CurrentState == GameState.VillageFightFinished)
            this.gameObject.SetActive(false);

    }
    
    private bool SpawnersActive()
    {
        foreach (EnemySpawner spawner in enemySpawners)
        {

            if (spawner.isActiveAndEnabled)
            {
                return true;
            }
            
        }

        return false;
    }
}

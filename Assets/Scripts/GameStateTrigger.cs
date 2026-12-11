using System;
using UnityEngine;

public class GameStateTrigger : MonoBehaviour
{
    [SerializeField] GameState requiredState;
    [SerializeField] private GameState setState;
     
    [SerializeField] private bool checkForTag = true;
    [SerializeField] private string tagToCheckFor = "Player";

    private AreaTrigger musicTrigger;
    
    private void OnEnable()
    {
        musicTrigger = this.GetComponent<AreaTrigger>();
    }

    private void OnTriggerEnter(Collider other)
    {
        
        if (checkForTag)
        {
            if (!other.CompareTag(tagToCheckFor)) return;

            if (GameStateManager.Instance.CurrentState != requiredState) return;
            
            ManualStateUpdate();
        }
    }

    public void ManualStateUpdate()
    {

        if (GameStateManager.Instance.CurrentState != requiredState)
            return;

        GameStateManager.Instance.SetState(setState);
        if (musicTrigger.isActiveAndEnabled)
            musicTrigger.PlayMusic();
        
        gameObject.SetActive(false);

    }
}

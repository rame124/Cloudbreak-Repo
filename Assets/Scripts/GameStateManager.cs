using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance;

    public UnityEvent villageAttackStarted;
    public UnityEvent villageAttackFinished;
    public UnityEvent skytemple;
    public UnityEvent startGolemFight;
    public UnityEvent golemDefeated;

    public GameState CurrentState; 
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad(gameObject); 
        }
        else
        {
            // Destroy(gameObject);
        }
    }

    public void SetState(GameState state)
    {
        if (CurrentState == state) return;
        CurrentState = state;
        Debug.Log(CurrentState + "set to state");

        switch (state)
        {
            // case GameState.ActivateGame:
            case GameState.VillageIntro:
                OnVillageIntro();
                break;
            case GameState.TrainingArea:         
                OnTrainingArea();
                break;
            case GameState.BridgeCollapse:
                break;
            case GameState.VillageAttack:
                villageAttackStarted.Invoke();
                break;
            case GameState.VillageFightFinished:
                villageAttackFinished.Invoke();
                break;
            case GameState.FlyToCloudTemple:
                skytemple.Invoke();
                break;
            case GameState.CloudTemple:
                break;
            case GameState.BossFight:
                startGolemFight.Invoke();
                break;
            // case GameState.GolemFight:       
            case GameState.CreditTransition:
                golemDefeated.Invoke();
                break;
        }
    }
    
    /* Trigger/State Funcs */
    
    private void OnVillageIntro()
    {
        /*activate game (transition from title screen. Maybe a nice little vignette fade in so it’s not so harsh) you are placed right outside your house in the village, 
            HUD goal:  is to head to training area*/

        DragonManager.Instance.SetInTraining(true);
        DragonManager.Instance.SetNoFlight(true);
        
        Debug.Log("Village Intro");
    }

    private void OnTrainingArea()
    {
        // Cross bridge to the training area, hit the dummies for a bit or hop straight on the dragon
        // HUD goal: hit training dummies and get on dragon
        
        Debug.Log("Training Area");

    }

    private void VillageAttack()
    {
        // Once you fly over the bridge on the dragon, you see enemies in your camp and everything on fire.
        // Trigger enemy spawns and flame/explosion VFX
        // HUD goal: Defeat the enemies and stop the attack on the village
        Debug.Log("Village Attack");
    }
    
    
    // more to come, im tired of typing
    
    private void OnBossFight()
    {
        // SceneManager.LoadScene("BossRoomScene"); or somn like that
    }
}


[Serializable]
public enum GameState
{
    ActivateGame, 
    VillageIntro, // Called: On game start; place character outside your village; Goal: go to training ground
    TrainingArea, // Called: Once at training area; tutorial; Goal: hit training dummies and get on dragon
    BridgeCollapse, // Called: Once on dragon; bridge collapse; Goal: fly back to village 
    VillageAttack, // Called: Once across the bridge; cutscene, enemies, vfx of village burning; Goal: defeat all enemies
    VillageFightFinished, // Called: once all enemies are killed; cutscene of Auphkei going to cloud temple; Goal: fly to cloud temple
    // somn somn scale up the verticle to the cloud temple
    FlyToCloudTemple, // Called: Once reached the top; cutscene around the cloud temple?; Goal: reach the entrance
    CloudTemple, // Called: Once reached the door; leave dragon behind and scale the temple; Goal: scale up the cloud temple
    BossFight, // Called: Once reached boss fight entrance; cutscene?? and aupkie fight start; Goal: Stop Auphkei
    //GolemFight, // Called: Once Auphkei summons golem; start golem fight; Goal: Defeat Ranto
    //GolemDefeated, // Called: Once the golem is defeated; Auphkei flees, cutscene/blurb; Goal: ?
    CreditTransition // Called: once last spot (cliff?) reached and you look over the world, cutscene and then transition to end creds
        
        
}

using System;
using KinematicCharacterController;
using UnityEngine;

public class GolemPerception : MonoBehaviour
{

    public Transform player;
    public Vector3 lastKnownLocation { get; private set; }

    private KinematicCharacterMotor playerMovement;
    private GolemController golemCon;
    
    public void PlayerLost() => lastKnownLocation = player.position;

    private void Start()
    {
        playerMovement = player.GetComponent<KinematicCharacterMotor>();
        golemCon = this.GetComponent<GolemController>();
    }

    private void OnEnable()
    {
        ActivePlayerTracker.playerActive += UpdateActivePlayer;
    }

    private void OnDisable()
    {
        ActivePlayerTracker.playerActive -= UpdateActivePlayer;
    }

    private void UpdateActivePlayer(Transform newPlayer) => player = newPlayer;

    public Vector3 PredictPosition (float projectileSpeed)
    {

        Vector3 pos = GetTarget();
        Vector3 dir = KCC().Velocity;
        float dist = (pos - this.transform.position).magnitude;

        return pos + (dist/projectileSpeed * dir);

    }

    public Vector3 GetTarget()
    {

        if (!golemCon.IsPlayerVisible())
            return lastKnownLocation;

        return player.position;

    }

    private KinematicCharacterMotor KCC()
    {
        if (player.gameObject.activeSelf)
            playerMovement = player.GetComponent<KinematicCharacterMotor>();

        return playerMovement;
        
        
    }
    
}

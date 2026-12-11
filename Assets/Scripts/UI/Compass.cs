using System;
using UnityEngine;
using TMPro;

public class Compass : MonoBehaviour
{
    public Transform player;               // Assign your player object
    public TextMeshProUGUI compassText;    // Assign the TMP text in the Canvas

    void Update()
    {
        float heading = player.eulerAngles.y;
        compassText.text = GetDirection(heading);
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
    
    string GetDirection(float angle)
    {
        angle = angle % 360f;

        if (angle >= 337.5f || angle < 22.5f) return "N";
        if (angle < 67.5f) return "NE";
        if (angle < 112.5f) return "E";
        if (angle < 157.5f) return "SE";
        if (angle < 202.5f) return "S";
        if (angle < 247.5f) return "SW";
        if (angle < 292.5f) return "W";
        return "NW";
    }
}

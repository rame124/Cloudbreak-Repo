using System;
using UnityEngine;

public class ControlsUISwapper : MonoBehaviour
{

    [SerializeField] private InputStateTracker controlsMonitor;
    [SerializeField] private GameObject playerKeyboard;
    [SerializeField] private GameObject playerController;
    [SerializeField] private GameObject dragonKeyboard;
    [SerializeField] private GameObject dragonController;

    private void OnEnable()
    {
        if (controlsMonitor.usingController)
        {
            dragonController.SetActive(true);
            playerController.SetActive(true);
            dragonKeyboard.SetActive(false);
            playerKeyboard.SetActive(false);
        }
        else
        {
            dragonKeyboard.SetActive(true);
            playerKeyboard.SetActive(true);
            dragonController.SetActive(false);
            playerController.SetActive(false);
        }
    }
}

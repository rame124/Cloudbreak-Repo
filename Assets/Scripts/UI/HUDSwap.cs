using System;
using UnityEngine;

public class HUDSwap : MonoBehaviour
{

    [SerializeField] private GameObject playerHealthBar;
    [SerializeField] private GameObject dragonHealthBar;
    [SerializeField] private GameObject playerStaminaBar;
    [SerializeField] private GameObject[] hudElements;
    [SerializeField] private GameObject bossHUD;
    [SerializeField] private GameObject compass;

    [SerializeField] private GameObject dialogueBox;
    

    private GameObject activeHealthBar;

    private void Start()
    {
        dragonHealthBar.SetActive(false);

        playerHealthBar.SetActive(true);
        playerStaminaBar.SetActive(true);
        
        bossHUD.SetActive(false);
    }



    private void OnEnable()
    {
        DragonManager.DragonMounted += SwapHealth;

        if (DragonManager.Instance != null)
            if (DragonManager.Instance.State == DragonManager.DragonState.Mounted &&
                !dragonHealthBar.activeSelf)
                SwapHealth();
    }

    private void OnDisable()
    {
        DragonManager.DragonMounted -= SwapHealth;
    }

    private void SwapHealth()
    {

        if (dialogueBox.activeInHierarchy)
            return;
        
        if (!dragonHealthBar.activeSelf)
        {
            dragonHealthBar.SetActive(true);

            playerHealthBar.SetActive(false);
            playerStaminaBar.SetActive(false);
        }
        else
        {
            playerHealthBar.SetActive(true);
            playerStaminaBar.SetActive(true);

            dragonHealthBar.SetActive(false);
        }
    }

    public void HideHUDElements()
    {
        activeHealthBar = dragonHealthBar.activeInHierarchy
            ? dragonHealthBar
            : playerHealthBar;

        dragonHealthBar.SetActive(false);

        playerHealthBar.SetActive(false);
        playerStaminaBar.SetActive(false);

        foreach (GameObject elem in hudElements)
        {
            elem.SetActive(false);
        }
    }

    public void EnableHUDElements()
    {
        activeHealthBar.SetActive(true);

        if (activeHealthBar != dragonHealthBar)
        {
            playerStaminaBar.SetActive(true);
        }

        foreach (GameObject elem in hudElements)
        {
            elem.SetActive(true);
        }
    }
    
    public void ShowBossHUD()
    {
        bossHUD.SetActive(true);

        if (compass != null)
            compass.SetActive(false);
    }

    public void HideBossHUD()
    {
        bossHUD.SetActive(false);

        if (compass != null)
            compass.SetActive(true);
    }
}
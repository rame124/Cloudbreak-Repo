using System;
using UnityEngine;

public class Laser : MonoBehaviour
{
    [SerializeField] private float destroyTime;
    [SerializeField] private float laserWarnTime;
    [SerializeField] Collider laserCollider;
    [SerializeField] private GameObject laserObj;
    [SerializeField] private GameObject laserWarnObj;
    private float timer;

    private void OnEnable()
    {
        laserWarnObj.SetActive(true);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= destroyTime)
        {
            Destroy(gameObject);
        }
        
        if (timer >= laserWarnTime)
        {
            laserWarnObj.SetActive(false);
            laserObj.SetActive(true);
            laserCollider.enabled = true;
        }

        
        
    }
}

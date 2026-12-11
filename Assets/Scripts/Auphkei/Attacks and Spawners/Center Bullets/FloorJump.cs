using System;
using UnityEngine;

public class FloorJump : MonoBehaviour
{
    [SerializeField] private float destroyTime;
    [SerializeField] private float bulletSpeed;
    private void Start()
    {
        Destroy(gameObject, destroyTime);
    }

    private void Update()
    {
        transform.localScale += new Vector3(Time.deltaTime * bulletSpeed, 0f, Time.deltaTime * bulletSpeed);
    }
    
}

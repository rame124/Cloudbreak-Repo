using System;
using UnityEngine;

public class OutwardBullet : MonoBehaviour
{
    [SerializeField] private float destroyTime;
    [SerializeField] private float bulletSpeed;
    private void Start()
    {
        Destroy(gameObject, destroyTime);
    }

    private void Update()
    {
        transform.Translate(Time.deltaTime *  bulletSpeed * Vector3.forward);
    }
}

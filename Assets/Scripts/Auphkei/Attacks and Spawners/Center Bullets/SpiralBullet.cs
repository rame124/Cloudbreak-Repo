using System;
using UnityEngine;

public class SpiralBullet : MonoBehaviour
{
    [SerializeField] private float destroyTime;
    [SerializeField] private float bulletSpeed;
    [SerializeField] private float turnAngle;
    [SerializeField] private float turnDecay = 40f; 
    
    private void Start()
    {
        Destroy(gameObject, destroyTime);
    }

    private void Update()
    {
        transform.Rotate(0f, turnAngle * Time.deltaTime, 0f);
        transform.Translate(Time.deltaTime *  bulletSpeed * Vector3.forward);
        turnAngle = Mathf.MoveTowards(turnAngle, 0f, turnDecay * Time.deltaTime);

    }
}
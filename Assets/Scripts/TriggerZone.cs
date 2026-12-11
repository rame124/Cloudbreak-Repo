using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class TriggerZone : MonoBehaviour
{
    public UnityEvent zoneEntered;
    public UnityEvent zoneLeft;

    [SerializeField] private bool checkForTag;
    [SerializeField] private string tagToCheckFor;

    private void OnTriggerEnter(Collider other)
    {
        if (checkForTag)
        {       
            if (other.CompareTag(tagToCheckFor))
                zoneEntered.Invoke();
        }
        else
            zoneEntered.Invoke();
    }

    private void OnTriggerExit(Collider other)
    {
        if (checkForTag)
        {
            if(other.CompareTag(tagToCheckFor))
                zoneLeft.Invoke();
        }
        else
            zoneLeft.Invoke();
    }
}

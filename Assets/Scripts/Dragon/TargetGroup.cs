/// <summary>
/// This script finds any number of enemies and then determines the center area of them
/// so the dragon can lock onto that area while flying. Is placed whenever the dragon makes an attack
/// Authored by Britt Boughan 10/21/2026
/// Utilized ChatGPT to assist with troubleshooting the LateUpdate section.
/// This section partially worked and needed logic rearrangment to make it consistent and useful.

using System;
using System.Collections.Generic;
using UnityEngine;

public class TargetGroup : MonoBehaviour
{
    
    public static Action OutofEnemies;
    
    [Header("Targeting")]
    [SerializeField] private Transform targetingSphere;
    [SerializeField] private LayerMask targetingLayers;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float targetingRange = 100f;
    [SerializeField] private float targetingRadius = 15f;
    [SerializeField] private string enemyTag;
    [SerializeField] private float emptyGroupDelay = 0.5f;
    
    [Header("Targeting Visuals")]
    [SerializeField] private LineRenderer[] sphereLines;
    [SerializeField] private Material sphereMaterial;
    [SerializeField] private int sphereSegments = 64;
    [SerializeField] private float sphereLineWidth = 0.1f;
    [SerializeField] private Color sphereColor = Color.white;

    private Camera cam;
    
    private List<Transform> enemies = new List<Transform>();

    private Vector3 sum;

    private float emptyGroupTimer;
    private bool outOfEnemiesInvoked = false;
    private bool targetLocked;

    private void Start()
    {
        cam = Camera.main;
        
        CreateWireSphere();
        ShowTargetingSphere(false);
    }
    
    private void OnEnable()
    {
        ClearTargets();
        
        emptyGroupTimer = 0f;
        outOfEnemiesInvoked = false;
    }

    private void Timer()
    {

        Debug.Log(sum/enemies.Count);
        
    }
    
    private void OnTriggerEnter(Collider other)
    {

        if(!targetLocked)
            return;
        
        if(other.CompareTag(enemyTag) && !enemies.Contains(other.transform))
            enemies.Add(other.transform);

    }

    private void OnTriggerExit(Collider other)
    {
        if(!targetLocked) return;
        
        if(other.CompareTag(enemyTag) && enemies.Contains(other.transform))
            enemies.Remove(other.transform);
    }

    private void LateUpdate()
    {
        // Remove any destroyed enemy references
        enemies.RemoveAll(enemy => enemy == null);

        if (enemies.Count == 0)
        {
            OutofEnemies?.Invoke();
            targetLocked = false;
            
            return;
        }

        // Reset the timer while enemies are present
        outOfEnemiesInvoked = false;

        TryLockTargets();
        
        //UpdateTargetPosition();
        
    }

    private void UpdateTargetPosition()
    {
        
        if(enemies.Count == 0)
            return;
        
        sum = Vector3.zero;

        foreach (Transform enemy in enemies)
        {
            sum += enemy.position;
        }

        transform.position = sum / enemies.Count;
        
    }

    public void ClearTargets()
    {
        targetLocked = false;
        enemies.Clear();
    }
    
    public bool TryLockTargets()
    {
        
        Collider[] potentialEnemies = Physics.OverlapSphere(
            targetingSphere.position, targetingRadius, enemyLayer);

        List<Transform> newEnemies = new();

        foreach (Collider hit in potentialEnemies)
        {
            if(!hit.CompareTag(enemyTag))
                continue;

            if (!newEnemies.Contains(hit.transform))
                newEnemies.Add(hit.transform);
        }
        
        if(newEnemies.Count == 0)
            return false;
        
        enemies.Clear();
        enemies.AddRange(newEnemies);

        UpdateTargetPosition();

        targetLocked = true;

        return true;

    }
    
    public void ShowTargetingSphere(bool show)
    {
        if(show)
            UpdateTargetingPosition();
        
        targetingSphere.gameObject.SetActive(show);
    }

    public void UpdateTargetingPosition()
    {

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, targetingRange,
                targetingLayers, QueryTriggerInteraction.Ignore))
            targetingSphere.position = hit.point;
        else
            targetingSphere.position = ray.GetPoint(targetingRange);

    }

    private void CreateWireSphere()
    {

        for (int i = 0; i < sphereLines.Length; i++)
        {

            LineRenderer line = sphereLines[i];

            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = sphereSegments;

            line.startWidth = sphereLineWidth;
            line.endWidth = sphereLineWidth;

            line.sharedMaterial = sphereMaterial;

            line.startColor = sphereColor;
            line.endColor = sphereColor;

            for (int j = 0; j < sphereSegments; j++)
            {

                float angle = j * Mathf.PI * 2f / sphereSegments;

                float x = Mathf.Cos(angle) * targetingRadius;
                float y = Mathf.Sin(angle) * targetingRadius;

                Vector3 position;

                switch (i)
                {
                    case 0:
                        position = new Vector3(x, y, 0f);
                        break;
                    case 1:
                        position = new Vector3(x, 0f, y);
                        break;
                    default:
                        position = new Vector3(0f, x, y);
                        break;
                }

                line.SetPosition(j, position);

            }

        }
        
    }
    
}


using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.VFX;

public class DragonFireSupport : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DragonManager dragonManager;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject targetArrowPrefab;
    [SerializeField] private Material ringMaterial;
    [SerializeField] private VisualEffect firePrefab;

    [Header("Targeting")]
    [SerializeField] private float maxTargetDistance = 60f;
    [SerializeField] private float maxScreenDistance = 0.3f;
    [SerializeField] private float arrowHeight = 2.5f;

    [Header("Ground Detection")]
    [Tooltip("Only select ground and terrain layers.")]
    [SerializeField] private LayerMask groundLayers;

    [Header("Fire Breath")]
    [SerializeField] private float fireRadius = 6f;
    [SerializeField] private float fireDamage = 40f;

    private InputAction supportInput;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
    }

    private void OnEnable()
    {
        supportInput =
            InputSystem.actions?.FindAction("DragonSupport");

        if (supportInput != null)
        {
            supportInput.performed += CallFireSupport;
        }
        else
        {
            Debug.LogWarning(
                "DragonSupport input action was not found."
            );
        }
    }

    private void OnDisable()
    {
        if (supportInput != null)
            supportInput.performed -= CallFireSupport;
    }

    private void CallFireSupport(InputAction.CallbackContext context)
    {
        CastFireSupport();
    }

    // Called by the skill wheel or the original input action.
    public void CastFireSupport()
    {
        if (!isActiveAndEnabled)
            return;

        if (dragonManager == null)
            dragonManager = DragonManager.Instance;

        if (dragonManager == null ||
            !dragonManager.CanFireSupport ||
            playerCamera == null)
        {
            return;
        }

        HealthSystem enemy = FindTarget();

        if (enemy == null)
        {
            Debug.Log("No enemy near screen center.");
            return;
        }

        // Find the ground below the selected enemy.
        Vector3 enemyPosition = enemy.transform.position;
        Vector3 groundPosition = enemyPosition;

        if (Physics.Raycast(
            enemyPosition + Vector3.up * 10f,
            Vector3.down,
            out RaycastHit hit,
            100f,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            groundPosition = hit.point;
        }
        else
        {
            Debug.LogWarning("No ground beneath fire target.");
            return;
        }

        // Arrow follows the enemy.
        GameObject arrow = null;

        if (targetArrowPrefab != null)
        {
            arrow = Instantiate(
                targetArrowPrefab,
                enemy.transform
            );

            arrow.transform.localPosition =
                Vector3.up * arrowHeight;
        }

        // Ring stays on the ground.
        GameObject ring = CreateRing(groundPosition);

        bool started = dragonManager.BeginFireSupport(
            groundPosition,
            fireRadius,
            fireDamage,
            firePrefab,
            arrow,
            ring
        );

        if (!started)
        {
            if (arrow != null)
                Destroy(arrow);

            if (ring != null)
                Destroy(ring);
        }
    }

    private HealthSystem FindTarget()
    {
        HealthSystem best = null;
        float bestDistance = maxScreenDistance;

        foreach (HealthSystem enemy in
            FindObjectsByType<HealthSystem>(
                FindObjectsSortMode.None))
        {
            if (enemy.IsDead || !enemy.CompareTag("Enemy"))
                continue;

            Vector3 center =
                enemy.transform.position + Vector3.up;

            Vector3 screen =
                playerCamera.WorldToViewportPoint(center);

            if (screen.z <= 0f ||
                screen.x < 0f ||
                screen.x > 1f ||
                screen.y < 0f ||
                screen.y > 1f)
            {
                continue;
            }

            float worldDistance = Vector3.Distance(
                playerCamera.transform.position,
                center
            );

            if (worldDistance > maxTargetDistance)
                continue;

            float distance = Vector2.Distance(
                new Vector2(screen.x, screen.y),
                new Vector2(0.5f, 0.5f)
            );

            if (distance >= bestDistance)
                continue;

            Vector3 direction =
                center - playerCamera.transform.position;

            // Make sure the enemy is not behind a wall.
            if (Physics.Raycast(
                playerCamera.transform.position,
                direction.normalized,
                out RaycastHit hit,
                direction.magnitude,
                ~0,
                QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<HealthSystem>() != enemy)
                    continue;
            }

            bestDistance = distance;
            best = enemy;
        }

        return best;
    }

    private GameObject CreateRing(Vector3 position)
    {
        GameObject ring =
            new GameObject("Dragon Fire Radius");

        // Slightly above the ground to avoid z-fighting.
        ring.transform.position =
            position + Vector3.up * 0.15f;

        LineRenderer line =
            ring.AddComponent<LineRenderer>();

        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 65;
        line.widthMultiplier = 0.15f;

        line.startColor = Color.red;
        line.endColor = Color.red;

        if (ringMaterial != null)
            line.material = ringMaterial;

        for (int i = 0; i < 65; i++)
        {
            float angle =
                i * Mathf.PI * 2f / 64f;

            Vector3 point = new Vector3(
                Mathf.Cos(angle) * fireRadius,
                0f,
                Mathf.Sin(angle) * fireRadius
            );

            line.SetPosition(i, point);
        }

        return ring;
    }
}

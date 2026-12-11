
using UnityEngine;
using UnityEngine.InputSystem;

public class DragonWingSupport : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DragonManager dragonManager;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject targetArrowPrefab;
    [SerializeField] private Material ringMaterial;
    [SerializeField] private GameObject wingEffectPrefab;

    [Header("Targeting")]
    [SerializeField] private float maxTargetDistance = 60f;
    [SerializeField] private float maxScreenDistance = 0.3f;
    [SerializeField] private float arrowHeight = 2.5f;

    [Tooltip("Only select ground and terrain layers.")]
    [SerializeField] private LayerMask groundLayers;

    [Header("Wing Beat")]
    [SerializeField] private float wingRadius = 8f;
    [SerializeField] private float knockbackDistance = 12f;

    private InputAction wingInput;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
    }

    private void OnEnable()
    {
        wingInput = InputSystem.actions?.FindAction("DragonWing");

        if (wingInput != null)
            wingInput.performed += CallWingAttack;
        else
            Debug.LogWarning("Create a DragonWing input action.");
    }

    private void OnDisable()
    {
        if (wingInput != null)
            wingInput.performed -= CallWingAttack;
    }

    private void CallWingAttack(InputAction.CallbackContext context)
    {
        CastWingSupport();
    }

    // Called by the skill wheel or the original input action.
    public void CastWingSupport()
    {
        if (!isActiveAndEnabled)
            return;

        if (dragonManager == null)
            dragonManager = DragonManager.Instance;

        if (dragonManager == null ||
            !dragonManager.CanWingSupport ||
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

        // Find the ground directly below the enemy.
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
            Debug.LogWarning("No ground beneath wing target.");
            return;
        }

        // Arrow stays above the selected enemy.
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

        // Ring appears at ground level.
        GameObject ring = CreateRing(groundPosition);

        bool started = dragonManager.BeginWingSupport(
            groundPosition,
            wingRadius,
            knockbackDistance,
            wingEffectPrefab,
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

            // Ignore enemies hidden behind walls.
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
            new GameObject("Dragon Wing Radius");

        // Small offset prevents flickering with the floor.
        ring.transform.position =
            position + Vector3.up * 0.15f;

        LineRenderer line =
            ring.AddComponent<LineRenderer>();

        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 65;
        line.widthMultiplier = 0.15f;

        line.startColor = Color.cyan;
        line.endColor = Color.cyan;

        if (ringMaterial != null)
            line.material = ringMaterial;

        for (int i = 0; i < 65; i++)
        {
            float angle =
                i * Mathf.PI * 2f / 64f;

            Vector3 point = new Vector3(
                Mathf.Cos(angle) * wingRadius,
                0f,
                Mathf.Sin(angle) * wingRadius
            );

            line.SetPosition(i, point);
        }

        return ring;
    }
}

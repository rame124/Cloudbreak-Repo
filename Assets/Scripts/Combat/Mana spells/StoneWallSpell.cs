using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(HealthSystem), typeof(ManaSystem))]
public class StoneWallSpell : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private StoneWall wallPrefab;
    [SerializeField] private Camera playerCamera;

    [Header("Spell Settings")]
    [SerializeField] private float spawnDistance = 5f;
    [SerializeField] private float cooldown = 20f;
    [SerializeField] private float manaCost = 30f;
    [SerializeField] private float castTime = 2f;
    [SerializeField] private Material previewMaterial;

    private Coroutine casting;
    private LineRenderer preview;
    private Material runtimeMaterial;

    public bool IsCasting => casting != null;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayers;
    [SerializeField] private LayerMask obstructionLayers;

    private HealthSystem health;
    private CharacterMovement movement;
    private InputAction spellInput;
    private float readyTime;
    private ManaSystem mana;

    public float CooldownRemaining => Mathf.Max(0f, readyTime - Time.time);
    public bool HasEnoughMana => mana != null && mana.HasMana(manaCost);

    [SerializeField] private GameObject SFX;

    private void Awake()
    {
        health = GetComponent<HealthSystem>();
        mana = GetComponent<ManaSystem>();
        movement = GetComponent<CharacterMovement>();

        if (playerCamera == null)
            playerCamera = Camera.main;
    }

    private void OnEnable()
    {
        spellInput = InputSystem.actions?.FindAction("StoneWall");

        if (spellInput != null)
            spellInput.performed += CastSpell;
    }

    private void OnDisable()
    {
        if (spellInput != null)
            spellInput.performed -= CastSpell;

        CancelCast();
    }

    // Keep the original keyboard binding working.
    private void CastSpell(InputAction.CallbackContext context)
    {
        CastStoneWall();
    }

    // The skill wheel calls this same method.
    public void CastStoneWall()
    {
        if (!isActiveAndEnabled || health.IsDead ||
            CooldownRemaining > 0f || !HasEnoughMana)
            return;

        if (movement != null && !movement.isActiveAndEnabled)
            return;

        if (wallPrefab == null || playerCamera == null)
            return;

        // Prevent multiple casts at the same time.
        if (casting != null)
            return;

        // Start the placement preview.
        casting = StartCoroutine(AimWall());
    }

    // Show the preview before spawning the wall.
    private IEnumerator AimWall()
    {
        CreatePreview();

        float elapsed = 0f;

        while (elapsed < Mathf.Max(0.01f, castTime))
        {
            // Cancel the spell if the player can no longer cast.
            if (health.IsDead || !HasEnoughMana ||
                (movement != null && !movement.isActiveAndEnabled))
            {
                ClearPreview();
                casting = null;
                yield break;
            }

            bool found = FindPlacement(
                out Vector3 position,
                out Quaternion rotation
            );

            if (preview != null)
            {
                preview.enabled = found;

                if (found)
                    DrawPreview(position, rotation);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // Check the final placement before spawning the wall.
        if (!health.IsDead && HasEnoughMana &&
            (movement == null || movement.isActiveAndEnabled) &&
            FindPlacement(out Vector3 finalPosition,
                          out Quaternion finalRotation) &&
            wallPrefab.CanPlace(finalPosition, finalRotation,
                                obstructionLayers) &&
            mana.TrySpendMana(manaCost))
        {
            StoneWall wall = Instantiate(
                wallPrefab,
                finalPosition,
                finalRotation
            );

            // Play the sound effect when the wall spawns.
            if (SFX != null)
            {
                Instantiate(SFX, finalPosition, Quaternion.identity);
            }

            wall.Initialize(obstructionLayers);

            readyTime = Time.time + Mathf.Max(0f, cooldown);
        }

        ClearPreview();
        casting = null;
    }

    // Find where the wall should be placed.
    private bool FindPlacement(
        out Vector3 spawnPosition,
        out Quaternion rotation)
    {
        spawnPosition = Vector3.zero;
        rotation = Quaternion.identity;

        if (playerCamera == null || wallPrefab == null)
            return false;

        // Place the wall in the camera's horizontal direction.
        Vector3 direction = playerCamera.transform.forward;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            direction = transform.forward;

        direction.y = 0f;
        direction.Normalize();

        spawnPosition = transform.position + direction * spawnDistance;

        Vector3 rayOrigin = spawnPosition + Vector3.up * 5f;

        if (!Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out RaycastHit hit,
            15f,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        spawnPosition = hit.point - Vector3.up * 0.05f;
        rotation = Quaternion.LookRotation(direction, Vector3.up);

        return true;
    }

    // Create the red placement line.
    private void CreatePreview()
    {
        GameObject obj = new GameObject("Stone Wall Preview");

        preview = obj.AddComponent<LineRenderer>();

        preview.useWorldSpace = true;
        preview.positionCount = 2;
        preview.startWidth = 0.12f;
        preview.endWidth = 0.12f;
        preview.startColor = Color.red;
        preview.endColor = Color.red;

        if (previewMaterial != null)
        {
            preview.sharedMaterial = previewMaterial;
        }
        else
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader != null)
            {
                runtimeMaterial = new Material(shader);
                preview.sharedMaterial = runtimeMaterial;
            }
        }
    }

    // Update the preview to match the wall's placement.
    private void DrawPreview(Vector3 position, Quaternion rotation)
    {
        BoxCollider box = wallPrefab.GetComponent<BoxCollider>();

        for (int i = 0; i < 2; i++)
        {
            Vector3 local = box.center;

            local.x += (i == 0 ? -1f : 1f) * box.size.x * 0.5f;
            local.y -= box.size.y * 0.5f;

            Vector3 point = position + rotation * local;

            // Keep the preview slightly above the ground.
            if (Physics.Raycast(
                point + Vector3.up * 5f,
                Vector3.down,
                out RaycastHit hit,
                15f,
                groundLayers,
                QueryTriggerInteraction.Ignore))
            {
                point = hit.point;
            }

            preview.SetPosition(i, point + Vector3.up * 0.08f);
        }
    }

    // Remove the placement preview.
    private void ClearPreview()
    {
        if (preview != null)
            Destroy(preview.gameObject);

        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);

        preview = null;
        runtimeMaterial = null;
    }

    // Cancel the current cast.
    private void CancelCast()
    {
        if (casting != null)
            StopCoroutine(casting);

        casting = null;

        ClearPreview();
    }
}
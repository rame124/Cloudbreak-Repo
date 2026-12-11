

using UnityEngine;

public class ArrowProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float lifetime = 8f;
    [SerializeField] private float collisionRadius = 0.15f;
    [SerializeField] private LayerMask collisionLayers = ~0;

    [Header("Damage")]
    [SerializeField] private float arrowDamage = 20f;

    private Transform harpoonSource;
    private float pullDuration;
    private float pullSpeed;

    public void SetHarpoon(Transform source, float duration, float speed)
    {
        harpoonSource = source;
        pullDuration = duration;
        pullSpeed = speed;
    }

    private float speed;
    private Vector3 flightDirection;
    private bool hasLaunched;
    private float expireTime;
    private Transform dragonRoot;
    public int damage = 10;

    public void Launch(
        float launchSpeed,
        Transform dragon,
        Vector3 shotDirection)
    {
        dragonRoot = dragon;
        speed = launchSpeed;
        flightDirection = shotDirection.normalized;

        // Point the arrow in its travel direction.
        if (flightDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(
                flightDirection,
                Vector3.up
            );
        }

        // Disable physical colliders so the arrow cannot push KCC.
        foreach (Collider collider in GetComponentsInChildren<Collider>())
        {
            collider.enabled = false;
        }

        hasLaunched = true;

        expireTime = Time.time + lifetime;
    }

    private void Update()
    {
        if (!hasLaunched)
            return;

        if (Time.time >= expireTime)
        {
            Destroy(gameObject);
            return;
        }

        float distance = speed * Time.deltaTime;

        // Ignore the firing crossbow and find the first valid impact.
        RaycastHit[] hits = Physics.SphereCastAll(transform.position,
            collisionRadius, flightDirection, distance, collisionLayers,
            QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (harpoonSource != null && hit.collider.transform.IsChildOf(harpoonSource))
                continue;

            hasLaunched = false;
            if (dragonRoot != null && hit.collider.transform.IsChildOf(dragonRoot))
            {
                DragonMovement dragon = dragonRoot.GetComponent<DragonMovement>();
                HealthSystem health = dragonRoot.GetComponent<HealthSystem>();
                if (health == null) health = dragonRoot.GetComponentInChildren<HealthSystem>();
                if (health == null) health = dragonRoot.GetComponentInParent<HealthSystem>();

                // Only a successful new attachment can deal damage.
                if (dragon != null && dragon.CanAttachHarpoon && health != null && !health.IsDead)
                {
                    dragon.AttachHarpoon(harpoonSource, pullDuration, pullSpeed);
                    if (dragon.HasHarpoon)
                    {
                        transform.position = hit.point;
                        transform.SetParent(hit.collider.transform, true);
                        dragon.SetHarpoonArrow(gameObject);
                        health.TakeDamage(arrowDamage, false, false);
                        Debug.Log("Harpoon attached: one hit applied.");
                        return;
                    }
                }
            }
            Destroy(gameObject);
            return;
        }

        transform.position += flightDirection * distance;
    }
}


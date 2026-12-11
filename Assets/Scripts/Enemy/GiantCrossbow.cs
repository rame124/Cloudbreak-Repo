
using UnityEngine;
using UnityEngine.Serialization;
using KinematicCharacterController;

public class GiantCrossbow : MonoBehaviour
{
    [SerializeField] private Transform dragonTarget;
    [SerializeField] private float detectionRange = 60f;

    [FormerlySerializedAs("rotatingHead")]
    [SerializeField] private Transform pivot;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Transform crossbowModel;
    [SerializeField] private float modelYawCorrection = 270f;

    [SerializeField] private float rotationSpeed = 120f;
    [SerializeField] private float minPitch = -45f;
    [SerializeField] private float maxPitch = 89f;

    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private float arrowSpeed = 100f;
    [SerializeField] private float fireCooldown = 3f;

    [SerializeField] private float harpoonDuration = 4f;
    [SerializeField] private float harpoonPullSpeed = 12f;
    [Header("Predictive Aiming")]
    [SerializeField, Range(0f, 1f)] private float predictionStrength = 0f;
    [SerializeField, Min(0f)] private float maxPredictionTime = 2f;
    [SerializeField, Min(0.1f)] private float aimTolerance = 10f;
    private float fireTimer;
    private Transform activeDragonTarget;
    private Transform cachedDragonRoot;
    private Transform cachedShootTarget;

    private Quaternion rotationOffset;

    private void Start()
    {
        if (pivot == null || firePoint == null || !firePoint.IsChildOf(pivot) || firePoint == pivot)
        {
            Debug.LogWarning(name + ": Assign Pivot and its child FirePoint.");
            enabled = false;
            return;
        }
        rotationOffset = Quaternion.Inverse(pivot.rotation) * firePoint.rotation;

        // Correct only the mesh, leaving the firing direction unchanged.
        if (crossbowModel != null && crossbowModel != pivot &&
            crossbowModel.IsChildOf(pivot) && !firePoint.IsChildOf(crossbowModel))
        {
            crossbowModel.rotation = Quaternion.AngleAxis(modelYawCorrection, pivot.up) * crossbowModel.rotation;
        }
        else
        {
            Debug.LogWarning(name + ": Assign the model separately from Pivot and FirePoint.");
        }
    }

    private void LateUpdate()
    {
        DragonManager manager = DragonManager.Instance;
        if (manager != null)
        {
            if (!manager.IsMounted || manager.Dragon == null)
                return;

            activeDragonTarget = FindShootTarget(manager.Dragon.transform);
        }
        else
        {
            activeDragonTarget = dragonTarget != null
                ? FindShootTarget(dragonTarget.GetComponentInParent<DragonMovement>() != null
                    ? dragonTarget.GetComponentInParent<DragonMovement>().transform
                    : dragonTarget)
                : null;
        }

        if (activeDragonTarget == null || cachedDragonRoot == null || !cachedDragonRoot.gameObject.activeInHierarchy ||
            pivot == null ||
             firePoint == null ||
            arrowPrefab == null)
        {
            return;
        }

        HealthSystem health =
            activeDragonTarget.GetComponentInParent<HealthSystem>();

        if (health != null && health.IsDead)
            return;

        if (Vector3.Distance(
            transform.position,
            activeDragonTarget.position) > detectionRange)
        {
            fireTimer = 0f;
            return;
        }

        Vector3 predictedPosition = PredictPosition();
        AimAtDragon(predictedPosition);

        fireTimer -= Time.deltaTime;

        // Keep tracking, but do not fire while a harpoon is attached.
        DragonMovement dragon = cachedDragonRoot.GetComponentInParent<DragonMovement>();
        if (dragon == null || !dragon.CanAttachHarpoon || arrowPrefab == null)
            return;

        Vector3 shotDirection = predictedPosition - firePoint.position;
        if (fireTimer <= 0f && arrowSpeed > 0f &&
            shotDirection.sqrMagnitude > 0.001f &&
            Vector3.Angle(firePoint.forward, shotDirection) <= aimTolerance)
        {
            ShootArrow();
            fireTimer = fireCooldown;
        }
    }

    // Find the named aim point, even when the child object is disabled.
    private Transform FindShootTarget(Transform dragonRoot)
    {
        if (cachedDragonRoot != dragonRoot)
        {
            cachedDragonRoot = dragonRoot;
            cachedShootTarget = null;
        }

        if (cachedShootTarget == null || !cachedShootTarget.IsChildOf(dragonRoot) ||
            !IsShootTarget(cachedShootTarget))
        {
            cachedShootTarget = null;
            foreach (Transform child in dragonRoot.GetComponentsInChildren<Transform>(true))
            {
                if (child != dragonRoot && IsShootTarget(child))
                {
                    cachedShootTarget = child;
                    break;
                }
            }
        }

        if (cachedShootTarget != null)
            return cachedShootTarget;

        if (dragonTarget != null && dragonTarget.IsChildOf(dragonRoot))
            return dragonTarget;

        return dragonRoot;
    }

    private bool IsShootTarget(Transform target)
    {
        string targetName = target.name.Replace(" ", "").Replace("_", "");
        return string.Equals(targetName, "SHOOTHERE", System.StringComparison.OrdinalIgnoreCase);
    }

    // Like GolemPerception, use KCC velocity to lead the moving target.
    private Vector3 PredictPosition()
    {
        Vector3 position = activeDragonTarget.position;
        KinematicCharacterMotor motor = cachedDragonRoot.GetComponentInParent<KinematicCharacterMotor>();
        if (motor == null || arrowSpeed <= 0f)
            return position;

        Vector3 velocity = motor.Velocity * predictionStrength;
        float travelTime = Vector3.Distance(firePoint.position, position) / arrowSpeed;
        // Refine the travel time to account for the target moving during flight.
        for (int i = 0; i < 4; i++)
        {
            travelTime = Mathf.Clamp(travelTime, 0f, maxPredictionTime);
            travelTime = Vector3.Distance(firePoint.position, position + velocity * travelTime) / arrowSpeed;
        }
        return position + velocity * Mathf.Clamp(travelTime, 0f, maxPredictionTime);
    }

    private void AimAtDragon(Vector3 predictedPosition)
    {
        Vector3 direction =
            predictedPosition - firePoint.position;

        Vector3 horizontal = new Vector3(
            direction.x,
            0f,
            direction.z
        );

        float yaw = horizontal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(horizontal).eulerAngles.y
            : firePoint.eulerAngles.y;

        float pitch = Mathf.Clamp(
            Mathf.Atan2(direction.y, horizontal.magnitude)
                * Mathf.Rad2Deg,
            minPitch,
            maxPitch
        );

        Quaternion target =
            Quaternion.Euler(-pitch, yaw, 0f) * Quaternion.Inverse(rotationOffset);

        pivot.rotation = Quaternion.RotateTowards(
            pivot.rotation,
            target,
            rotationSpeed * Time.deltaTime
        );
    }

    private void ShootArrow()
    {
        Vector3 direction = firePoint.forward.normalized;

        GameObject arrow = Instantiate(
            arrowPrefab,
            firePoint.position,
            Quaternion.LookRotation(direction)
        );

        ArrowProjectile projectile =
            arrow.GetComponent<ArrowProjectile>();

        if (projectile != null)
        {
            projectile.Launch(
                arrowSpeed,
                cachedDragonRoot,
                direction
            );
            projectile.SetHarpoon(transform, harpoonDuration, harpoonPullSpeed);
        }
        else
        {
            Debug.LogWarning("Arrow prefab missing ArrowProjectile");
            Destroy(arrow);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );

        if (firePoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawRay(
                firePoint.position,
                firePoint.forward * 5f
            );
        }
    }
}




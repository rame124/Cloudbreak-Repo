
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class DragonAirstrikeFlight : MonoBehaviour
{
    [SerializeField] private Animator dragonAnimator;
    
    [Header("Flight")]
    [SerializeField] private float attackHeight = 8f;
    [SerializeField] private float flightSpeed = 24f;
    [SerializeField] private float circleRadius = 14f;
    [SerializeField] private float circleSeconds = 4f;
    

    [Header("Attack Timing")]
    [SerializeField] private float fireSeconds = 2f;
    [SerializeField] private float wingPause = 0.8f;

    private DragonManager manager;
    private Camera viewCamera;

    private Vector3 target;
    private float radius;
    private float damage;
    private float knockbackDistance;

    private VisualEffect firePrefab;
    private GameObject wingEffectPrefab;

    private GameObject marker;
    private GameObject ring;

    private bool isWingAttack;

    // Existing fire support entry point.
    public void Begin(
        DragonManager dragonManager,
        Vector3 position,
        float areaRadius,
        float attackDamage,
        Camera camera,
        VisualEffect effect,
        GameObject arrow,
        GameObject areaRing,
        Animator animator,
        bool wingAttack = false)
    {
        manager = dragonManager;
        target = position;
        radius = areaRadius;
        damage = attackDamage;
        viewCamera = camera;
        firePrefab = effect;
        marker = arrow;
        ring = areaRing;
        isWingAttack = wingAttack;
        dragonAnimator = animator;

        StartCoroutine(Fly());
    }

    // New wing support entry point.
    public void BeginWing(
        DragonManager dragonManager,
        Vector3 position,
        float areaRadius,
        float pushDistance,
        Camera camera,
        GameObject effect,
        GameObject arrow,
        GameObject areaRing,
        Animator animator)
    {
        manager = dragonManager;
        target = position;
        radius = areaRadius;
        knockbackDistance = pushDistance;
        viewCamera = camera;
        wingEffectPrefab = effect;
        marker = arrow;
        ring = areaRing;
        isWingAttack = true;
        dragonAnimator = animator;

        StartCoroutine(Fly());
    }

    private IEnumerator Fly()
    {
        dragonAnimator.SetBool("isFlying", true);
        dragonAnimator.SetBool("isAscending", true);
        dragonAnimator.Play("Flying");
        // ANIMATION (FLY): Support dragon begins airborne; enter the looping fly state.
        Vector3 start = transform.position;
        Vector3 end = target + Vector3.up * attackHeight;

        Vector3 control1 =
            Vector3.Lerp(start, end, 0.3f)
            + Vector3.up * 7f;

        Vector3 control2 =
            Vector3.Lerp(start, end, 0.7f)
            + Vector3.up * 4f;

        float duration = Mathf.Max(
            1.3f,
            Vector3.Distance(start, end) / Mathf.Max(1f, flightSpeed)
        );

        float elapsed = 0f;

        // Fly toward the marked area.
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f, 1f, Mathf.Clamp01(elapsed / duration)
            );

            Vector3 position = DragonManager.Bezier(
                start, control1, control2, end, t
            );

            Vector3 next = DragonManager.Bezier(
                start, control1, control2, end,
                Mathf.Min(1f, t + 0.02f)
            );

            MoveTo(position, next - position);

            yield return null;
        }

        // The warning indicators disappear when the attack hits.
        RemoveIndicators();

        if (isWingAttack)
        {
            // ANIMATION (WING BEAT): Trigger the wing attack clip here.
            // When integrating animation events, synchronize WingBeat() with the wing impact
            // and replace this immediate call rather than applying knockback twice.
            WingBeat();

            yield return new WaitForSeconds(wingPause);
        }
        else
        {
            dragonAnimator.Play("FireBreath");
            // ANIMATION (FIRE BREATH): Start the breath clip here.
            // Synchronize the existing fire VFX and DamageEnemies() with the breath release.
            GameObject fire = null;

            if (firePrefab != null)
            {
                Vector3 direction =
                    (target - transform.position).normalized;

                firePrefab.Play();
                
            }

            else
            {
                Debug.LogWarning("Fire support prefab is not assigned.");
            }

            DamageEnemies();

            yield return new WaitForSeconds(fireSeconds);

            // ANIMATION (FIRE BREATH END): End the breath state after fireSeconds.
            if (fire != null)
            {
                Destroy(fire, 8f);
            }
        }

        // ANIMATION (FLY): Return to looping flight after either support attack.
        // Circle around the area after the attack.
        float angle = Mathf.Atan2(
            transform.position.z - target.z,
            transform.position.x - target.x
        );

        float turnElapsed = 0f;

        while (turnElapsed < circleSeconds)
        {
            turnElapsed += Time.deltaTime;

            angle += Mathf.PI * 2f /
                     circleSeconds * Time.deltaTime;

            Vector3 point =
                target + new Vector3(
                    Mathf.Cos(angle) * circleRadius,
                    attackHeight + 6f,
                    Mathf.Sin(angle) * circleRadius
                );

            Vector3 previous = transform.position;

            Vector3 next = Vector3.MoveTowards(
                previous,
                point,
                flightSpeed * Time.deltaTime
            );

            MoveTo(next, next - previous);

            yield return null;
        }

        // Leave the screen.
        Vector3 exitDirection =
            viewCamera != null
                ? viewCamera.transform.right
                : transform.right;

        Vector3 exit =
            transform.position +
            exitDirection * 110f +
            Vector3.up * 20f;

        float exitElapsed = 0f;

        while (exitElapsed < 12f)
        {
            exitElapsed += Time.deltaTime;

            Vector3 previous = transform.position;

            Vector3 next = Vector3.MoveTowards(
                previous,
                exit,
                flightSpeed * Time.deltaTime
            );

            MoveTo(next, next - previous);

            if (exitElapsed > 1f && !IsVisible())
                break;

            yield return null;
        }

        if (manager != null)
            manager.FinishFireSupport();
        else
            Destroy(gameObject);
    }

    private void WingBeat()
    {
        dragonAnimator.SetBool("WingBeatAttack", true);
        // Spawn a shockwave effect at the ground target.
        if (wingEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                wingEffectPrefab,
                target + Vector3.up * 0.2f,
                Quaternion.identity
            );

            Destroy(effect, 5f);
        }

        HashSet<HealthSystem> pushed =
            new HashSet<HealthSystem>();

        Collider[] hits = Physics.OverlapSphere(
            target,
            radius,
            ~0,
            QueryTriggerInteraction.Collide
        );

        foreach (Collider hit in hits)
        {
            HealthSystem health =
                hit.GetComponentInParent<HealthSystem>();

            if (health == null ||
                health.IsDead ||
                !health.CompareTag("Enemy") ||
                !pushed.Add(health))
            {
                continue;
            }

            EnemyMovement movement =
                health.GetComponent<EnemyMovement>();

            if (movement == null)
                continue;

            Vector3 direction =
                health.transform.position - target;

            direction.y = 0f;

            // If an enemy is exactly in the center,
            // push it away from the dragon instead.
            if (direction.sqrMagnitude < 0.001f)
            {
                direction =
                    health.transform.position - transform.position;

                direction.y = 0f;
            }

            if (direction.sqrMagnitude < 0.001f)
                direction = transform.forward;

            movement.ApplyKnockback(
                direction.normalized,
                knockbackDistance,
                0.6f
            );
        }

        dragonAnimator.SetBool("WingBeatAttack", false);
        Debug.Log("Dragon Wing Beat pushed " + pushed.Count + " enemies.");
    }

    private void DamageEnemies()
    {
        HashSet<HealthSystem> damaged =
            new HashSet<HealthSystem>();

        Collider[] hits = Physics.OverlapSphere(
            target,
            radius,
            ~0,
            QueryTriggerInteraction.Collide
        );

        foreach (Collider hit in hits)
        {
            HealthSystem health =
                hit.GetComponentInParent<HealthSystem>();

            if (health == null ||
                health.IsDead ||
                !health.CompareTag("Enemy") ||
                !damaged.Add(health))
            {
                continue;
            }

            health.TakeDamage(damage, false, false);
        }
    }

    private void MoveTo(Vector3 position, Vector3 direction)
    {
        transform.position = position;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction),
                6f * Time.deltaTime
            );
        }
    }

    private bool IsVisible()
    {
        if (viewCamera == null)
            return false;

        Plane[] planes =
            GeometryUtility.CalculateFrustumPlanes(viewCamera);

        foreach (Renderer renderer in
                 GetComponentsInChildren<Renderer>())
        {
            if (renderer.enabled &&
                GeometryUtility.TestPlanesAABB(
                    planes,
                    renderer.bounds))
            {
                return true;
            }
        }

        return false;
    }

    private void RemoveIndicators()
    {
        if (marker != null)
            Destroy(marker);

        if (ring != null)
            Destroy(ring);
    }

    private void OnDestroy()
    {
        RemoveIndicators();
    }
}


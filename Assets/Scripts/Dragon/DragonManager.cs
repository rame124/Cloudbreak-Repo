
using System;
using System.Collections;
using KinematicCharacterController;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.VFX;

public class DragonManager : MonoBehaviour
{
    public static DragonManager Instance { get; private set; }
    
    [SerializeField] private Animator dragonAnimator;

    public static Action DragonMounted;

    public enum DragonState
    {
        None,
        Summoning,
        Available,
        Mounted,
        FireSupport,
        WingSupport,
        Leaving
    }

    [Header("Dragon")]
    [SerializeField] private Transform dragon;
    [SerializeField] private Transform player;
    [SerializeField] private Camera camera;

    [Header("Shared Dragon Cooldown")]
    [SerializeField] private float sharedCooldown = 30f;
    private float dragonReadyTime;
    public float CooldownRemaining => Mathf.Max(0f, dragonReadyTime - Time.time);

    private void StartSharedCooldown()
    {
        dragonReadyTime = Time.time + Mathf.Max(0f, sharedCooldown);
    }

    public void ResetSharedCooldown() => dragonReadyTime = 0f;

    [Header("Availability")]
    [SerializeField] private bool summonUnavailable;
    [SerializeField] private bool fireSupportUnavailable;
    [SerializeField] private bool wingSupportUnavailable;
    [SerializeField] private float necessaryStaminaReserve;
    [SerializeField] private float wingbeatStaminaCost;
    [SerializeField] private float firebreathStaminaCost;

    [Header("Flight")]
    [SerializeField] private float offscreenDistance = 45f;
    [SerializeField] private float flightHeight = 15f;
    [SerializeField] private float flightSpeed = 22f;
    [SerializeField] private float turnSpeed = 6f;

    [Header("Unmount Departure")]
    [Tooltip("How long the dragon waits before flying away.")]
    [SerializeField] private float departureDelay = 3f;

    public DragonState State { get; private set; } = DragonState.None;

    public GameObject Dragon { get; private set; }
    public DragonMovement Movement { get; private set; }
    public KinematicCharacterMotor Motor { get; private set; }

    public Transform MountPoint { get; private set; }
    public Transform UnmountPoint { get; private set; }

    public bool IsMounted => State == DragonState.Mounted;

    // Always resolve the current controlled character, even when the human is inactive.
    public Transform ActiveCombatTarget => IsMounted && Dragon != null ? Dragon.transform : player;

    private bool inTraining;
    private bool noFlight;
    
    public void SetNoFlight(bool update) => noFlight = update;
    public void SetInTraining(bool update) => inTraining = update;

    public bool CanSummon =>
        CooldownRemaining <= 0f && Time.timeScale > 0f &&
        CombatStaminaManager.instance != null &&
        !summonUnavailable &&
        State == DragonState.None &&
        Dragon == null &&
        CombatStaminaManager.instance.Stamina() >= necessaryStaminaReserve &&
        !noFlight;

    public bool CanFireSupport =>
        CooldownRemaining <= 0f && Time.timeScale > 0f &&
        CombatStaminaManager.instance != null &&
        !fireSupportUnavailable &&
        State == DragonState.None &&
        Dragon == null &&
        CombatStaminaManager.instance.Stamina() >= necessaryStaminaReserve &&
        !inTraining;

    public bool CanWingSupport =>
        CooldownRemaining <= 0f && Time.timeScale > 0f &&
        CombatStaminaManager.instance != null &&
        !wingSupportUnavailable &&
        State == DragonState.None &&
        Dragon == null &&
        CombatStaminaManager.instance.Stamina() >= necessaryStaminaReserve &&
        !inTraining;

    public event Action<DragonState> StateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one DragonManager is allowed.");
            enabled = false;
            return;
        }

        Instance = this;

        if (camera == null)
            camera = Camera.main;
        
        //dragonAnimator.SetBool("isFlying", false);
    }

    private async void Start()
    {
        await Awaitable.FixedUpdateAsync();
        dragon.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (State != DragonState.None && Dragon == null)
            ClearDragon();
    }

    public void SetSummonUnavailable(bool value)
    {
        summonUnavailable = value;
    }

    public void SetFireSupportUnavailable(bool value)
    {
        fireSupportUnavailable = value;
    }

    public void SetWingSupportUnavailable(bool value)
    {
        wingSupportUnavailable = value;
    }

    private void SetState(DragonState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }

    private Vector3 OffscreenPosition()
    {
        Camera cam = camera != null
            ? camera
            : Camera.main;

        if (cam == null)
        {
            return player.position
                + Vector3.left * offscreenDistance
                + Vector3.up * flightHeight;
        }

        return cam.transform.position
            - cam.transform.right * offscreenDistance
            + cam.transform.forward * 12f
            + Vector3.up * flightHeight;
    }

    private bool CreateDragon(DragonState newState)
    {
        if (Dragon != null ||
            State != DragonState.None ||
            dragon == null)
        {
            return false;
        }

        // Prevent more than one dragon.
        /*if (FindFirstObjectByType<DragonMovement>(
            FindObjectsInactive.Include) != null)
        {
            Debug.LogWarning("A dragon already exists.");
            return false;
        }*/

        SetState(newState);

        DragonMovement.DragonRidden(false);

        /*Dragon = Instantiate(
            dragonPrefab,
            OffscreenPosition(),
            Quaternion.identity
        );*/

        Dragon = dragon.gameObject;
        Dragon.transform.position = OffscreenPosition();
        Dragon.transform.rotation = Quaternion.identity;
        Dragon.SetActive(true);

        Movement = Dragon.GetComponent<DragonMovement>();
        Motor = Dragon.GetComponent<KinematicCharacterMotor>();

        if (Movement == null || Motor == null)
        {
            Debug.LogError(
                "Dragon prefab needs DragonMovement and KCC."
            );

            Dragon.SetActive(false);
            ClearDragon();
            return false;
        }

        DisableDragonControl();

        MountPoint = FindChild("MountPoint");
        UnmountPoint = FindChild("UnmountPoint");

        ShowPlayerCamera();

        return true;
    }

    private Transform FindChild(string childName)
    {
        foreach (Transform child in
            Dragon.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName)
                return child;
        }

        return null;
    }

    private void DisableDragonControl()
    {
        if (Movement != null)
            Movement.enabled = false;

        DragonCombat combat = Dragon.GetComponent<DragonCombat>();

        if (combat != null)
            combat.enabled = false;

        if (Motor != null)
        {
            Motor.BaseVelocity = Vector3.zero;
            Motor.enabled = false;
        }

        foreach (Collider col in
            Dragon.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }
    }

    private void EnableDragonControl(
        Vector3 position,
        Quaternion rotation)
    {
        Dragon.transform.SetPositionAndRotation(
            position,
            rotation
        );

        Motor.SetPositionAndRotation(position, rotation);
        Motor.BaseVelocity = Vector3.zero;

        Movement.FinishSummon();

        foreach (Collider col in
            Dragon.GetComponentsInChildren<Collider>())
        {
            col.enabled = true;
        }

        Motor.enabled = true;

        // Keep KCC synchronized with the landing position.
        Motor.SetPositionAndRotation(position, rotation);
        Motor.BaseVelocity = Vector3.zero;

        Movement.enabled = true;

        DragonCombat combat = Dragon.GetComponent<DragonCombat>();

        if (combat != null)
            combat.enabled = true;
    }

    public bool Summon(Vector3 landingPosition)
    {
        if (!CanSummon ||
            !CreateDragon(DragonState.Summoning))
        {
            return false;
        }

        StartSharedCooldown();
        StartCoroutine(FlyInAndLand(landingPosition));
        return true;
    }

    private IEnumerator FlyInAndLand(Vector3 destination)
    {
        dragonAnimator.SetBool("isFlying", true);
        dragonAnimator.Play("Flying");
        // ANIMATION (FLY): Summoned dragon starts offscreen and already airborne.
        // Set the looping flight state here; DragonMovement is not driving this flight.
        Vector3 start = Dragon.transform.position;

        Vector3 control1 =
            Vector3.Lerp(start, destination, 0.35f)
            + Vector3.up * flightHeight;

        Vector3 control2 =
            Vector3.Lerp(start, destination, 0.75f)
            + Vector3.up * flightHeight * 0.65f;

        float duration = Mathf.Max(
            1.2f,
            Vector3.Distance(start, destination) /
            Mathf.Max(1f, flightSpeed)
        );

        float elapsed = 0f;

        while (elapsed < duration && Dragon != null)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            Vector3 position = Bezier(
                start,
                control1,
                control2,
                destination,
                t
            );

            Vector3 next = Bezier(
                start,
                control1,
                control2,
                destination,
                Mathf.Min(1f, t + 0.02f)
            );

            dragonAnimator.SetBool("isFlying", false);

            Vector3 direction = next - position;

            if (direction.sqrMagnitude > 0.001f)
            {
                Dragon.transform.rotation = Quaternion.Slerp(
                    Dragon.transform.rotation,
                    Quaternion.LookRotation(direction),
                    turnSpeed * Time.deltaTime
                );
            }
            
            // ANIMATION (END FLIGHT): During the final approach, trigger landing once
            // before arrival, allowing the clip to finish at the destination.
            Dragon.transform.position = position;

            yield return null;
        }

        if (Dragon == null)
            yield break;

        Vector3 face = player != null
            ? player.position - destination
            : Vector3.forward;

        face.y = 0f;

        Quaternion rotation = Dragon.transform.rotation;

        if (face.sqrMagnitude > 0.01f)
            rotation = Quaternion.LookRotation(face);

        // ANIMATION (IDLE): Return to ground idle after the landing sequence.
        EnableDragonControl(destination, rotation);

        SetState(DragonState.Available);

        ShowPlayerCamera();
    }

    public bool SetMounted(bool mounted)
    {
        if (mounted && State != DragonState.Available)
            return false;

        if (!mounted && State != DragonState.Mounted)
            return false;

        DragonMovement.DragonRidden(mounted);
        DragonMounted?.Invoke();

        SetState(
            mounted
                ? DragonState.Mounted
                : DragonState.Available
        );

        return true;
    }

    // Called by DragonMountManager after unmounting.
    public void LeaveAfterUnmount()
    {
        if (State != DragonState.Available || Dragon == null)
            return;

        SetState(DragonState.Leaving);

        DragonMovement.DragonRidden(false);

        ShowPlayerCamera();

        // Wait on the ground before taking off.
        StartCoroutine(DelayedDeparture());
    }

    private IEnumerator DelayedDeparture()
    {
        yield return new WaitForSeconds(departureDelay);

        if (Dragon == null)
            yield break;

        // Disable KCC only after the waiting period.
        DisableDragonControl();

        yield return StartCoroutine(FlyAway());
    }

    private IEnumerator FlyAway()
    {
        dragonAnimator.SetBool("isFlying", true);
        dragonAnimator.Play("Flying");
        // ANIMATION (START FLIGHT): Trigger takeoff once for the unmounted departure.
        // Transition into the looping fly animation as the dragon leaves.
        Vector3 start = Dragon.transform.position;

        Camera cam = camera != null
            ? camera
            : Camera.main;

        Vector3 direction = cam != null
            ? cam.transform.right
            : Vector3.right;

        Vector3 destination =
            start +
            direction * 100f +
            Vector3.up * 35f;

        Vector3 control1 =
            start +
            Vector3.up * 20f +
            Dragon.transform.forward * 10f;

        Vector3 control2 =
            Vector3.Lerp(start, destination, 0.65f) +
            Vector3.up * 15f;

        float elapsed = 0f;
        float duration = 5f;

        while (Dragon != null && elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 position = Bezier(
                start,
                control1,
                control2,
                destination,
                t
            );

            Vector3 next = Bezier(
                start,
                control1,
                control2,
                destination,
                Mathf.Min(1f, t + 0.02f)
            );

            Vector3 directionToNext = next - position;

            if (directionToNext.sqrMagnitude > 0.001f)
            {
                Dragon.transform.rotation = Quaternion.Slerp(
                    Dragon.transform.rotation,
                    Quaternion.LookRotation(directionToNext),
                    turnSpeed * Time.deltaTime
                );
            }

            Dragon.transform.position = position;

            if (elapsed > 1f && !DragonVisible())
                break;

            yield return null;
        }

        DestroyDragon();
    }

    private bool DragonVisible()
    {
        if (camera == null || Dragon == null)
            return false;

        Plane[] planes =
            GeometryUtility.CalculateFrustumPlanes(camera);

        foreach (Renderer renderer in
            Dragon.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled)
                continue;

            if (GeometryUtility.TestPlanesAABB(
                planes,
                renderer.bounds))
            {
                return true;
            }
        }

        return false;
    }

    public bool BeginFireSupport(
        Vector3 position,
        float radius,
        float damage,
        VisualEffect firePrefab,
        GameObject marker,
        GameObject ring)
    {
        if (!CanFireSupport ||
            !CreateDragon(DragonState.FireSupport))
        {
            return false;
        }

        DragonAirstrikeFlight flight =
            Dragon.AddComponent<DragonAirstrikeFlight>();
        
        StartSharedCooldown();
        CombatStaminaManager.instance.TryUseStamina(firebreathStaminaCost);

        flight.Begin(
            this,
            position,
            radius,
            damage,
            camera,
            firePrefab,
            marker,
            ring,
            dragonAnimator,
            false
        );

        return true;
    }

    public bool BeginWingSupport(
        Vector3 position,
        float radius,
        float knockbackDistance,
        GameObject wingEffect,
        GameObject marker,
        GameObject ring)
    {
        if (!CanWingSupport ||
            !CreateDragon(DragonState.WingSupport))
        {
            return false;
        }

        DragonAirstrikeFlight flight =
            Dragon.AddComponent<DragonAirstrikeFlight>();

        StartSharedCooldown();
        CombatStaminaManager.instance.TryUseStamina(wingbeatStaminaCost);
        
        flight.BeginWing(
            this,
            position,
            radius,
            knockbackDistance,
            camera,
            wingEffect,
            marker,
            ring,
            dragonAnimator
        );

        return true;
    }

    public void FinishFireSupport()
    {
        if (State != DragonState.FireSupport &&
            State != DragonState.WingSupport &&
            State != DragonState.Leaving)
        {
            return;
        }

        DestroyDragon();
    }

    private void DestroyDragon()
    {
        
        if (Dragon != null)
            Dragon.SetActive(false); //Destroy(Dragon);

        ClearDragon();
    }

    private void ClearDragon()
    {
        DragonMovement.DragonRidden(false);

        Dragon = null;
        Movement = null;
        Motor = null;
        MountPoint = null;
        UnmountPoint = null;

        SetState(DragonState.None);
    }

    private void ShowPlayerCamera()
    {
        if (CameraManager.Instance != null)
        {
            CameraManager.Instance.UpdateCamera(
                "Character Camera"
            );
        }
    }

    public static Vector3 Bezier(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d,
        float t)
    {
        float u = 1f - t;

        return u * u * u * a
            + 3f * u * u * t * b
            + 3f * u * t * t * c
            + t * t * t * d;
    }
    
}

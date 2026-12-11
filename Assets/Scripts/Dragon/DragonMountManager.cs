
using KinematicCharacterController;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class DragonMountManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private DragonManager dragonManager;
    [SerializeField] private CinemachineCamera dragonCamera;

    [Header("Summoning")]
    [SerializeField] private float summonDistance = 8f;
    [SerializeField] private LayerMask groundLayers = ~0;

    [Header("Mounting")]
    [SerializeField] private float mountDistance = 8f;

    private CharacterMovement playerMovement;
    private KinematicCharacterMotor playerMotor;

    private InputAction summonInput;
    private InputAction mountInput;

    private bool mounted;

    private void Awake()
    {
        if (player == null)
            player = transform;

        if (playerCamera == null)
            playerCamera = Camera.main;

        playerMovement = player.GetComponent<CharacterMovement>();
        playerMotor = player.GetComponent<KinematicCharacterMotor>();
    }

    private void Start()
    {
        if (dragonManager == null)
            dragonManager = DragonManager.Instance;

        DragonMovement.DragonRidden(false);

        if (CameraManager.Instance != null)
            CameraManager.Instance.UpdateCamera("Character Camera");
    }

    private void OnEnable()
    {
        summonInput = InputSystem.actions?.FindAction("Summon");
        mountInput = InputSystem.actions?.FindAction("Mount");

        if (summonInput != null)
            summonInput.performed += SummonPressed;

        if (mountInput != null)
            mountInput.performed += MountPressed;
    }

    private void OnDisable()
    {
        if (summonInput != null)
            summonInput.performed -= SummonPressed;

        if (mountInput != null)
            mountInput.performed -= MountPressed;
    }

    private void LateUpdate()
    {
        // Keep the player seated on the dragon.
        if (!mounted ||
            dragonManager == null ||
            dragonManager.MountPoint == null)
        {
            return;
        }

        Transform point = dragonManager.MountPoint;

        player.SetPositionAndRotation(
            point.position,
            point.rotation
        );
    }

    private void SummonPressed(InputAction.CallbackContext context)
    {
        SummonDragon();
    }

    // Called by the skill wheel or the original input action.
    public void SummonDragon()
    {
        if (!isActiveAndEnabled)
            return;

        if (dragonManager == null)
            dragonManager = DragonManager.Instance;

        if (dragonManager == null || !dragonManager.CanSummon)
            return;

        // Find a position in front of the player.
        Vector3 forward = player.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 landingPosition =
            player.position + forward * summonDistance;

        // Find the ground below the landing position.
        if (Physics.Raycast(
            landingPosition + Vector3.up * 50f,
            Vector3.down,
            out RaycastHit hit,
            100f,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            landingPosition = hit.point;
        }
        else
        {
            Debug.LogWarning("No ground found for dragon landing.");
            return;
        }

        if (dragonManager.Summon(landingPosition))
        {
            Debug.Log("Dragon summoned.");
        }
    }

    private void MountPressed(InputAction.CallbackContext context)
    {
        if (dragonManager == null)
            dragonManager = DragonManager.Instance;

        if (dragonManager == null ||
            playerMotor == null ||
            playerMovement == null)
        {
            return;
        }

        if (dragonManager.IsMounted)
            Unmount();
        else
            Mount();
    }

    private void Mount()
    {
        if (dragonManager.State != DragonManager.DragonState.Available)
        {
            Debug.Log("Dragon is not available for mounting.");
            return;
        }

        if (dragonManager.MountPoint == null)
        {
            Debug.LogWarning("Dragon MountPoint is missing.");
            return;
        }

        if (dragonManager.Movement == null ||
            dragonManager.Movement.IsFlying)
        {
            return;
        }

        // Check distance to the mount point, not dragon center.
        Vector3 playerPosition = player.position;
        Vector3 mountPosition = dragonManager.MountPoint.position;

        playerPosition.y = 0f;
        mountPosition.y = 0f;

        float distance = Vector3.Distance(
            playerPosition,
            mountPosition
        );

        if (distance > mountDistance)
        {
            Debug.Log("Too far from dragon: " + distance);
            return;
        }

        if (!dragonManager.SetMounted(true))
            return;

        mounted = true;

        //playerMovement.enabled = false;

        playerMotor.BaseVelocity = Vector3.zero;
        //playerMotor.enabled = false;

        // turns off the player object and all underlying components
        player.gameObject.SetActive(false);

        Transform point = dragonManager.MountPoint;

        player.SetPositionAndRotation(
            point.position,
            point.rotation
        );

        playerMotor.SetPositionAndRotation(
            point.position,
            point.rotation
        );

        playerMotor.BaseVelocity = Vector3.zero;

        /*if (dragonCamera != null)
        {
            dragonCamera.Follow = dragonManager.Dragon.transform;
            dragonCamera.LookAt = dragonManager.Dragon.transform;
        }*/

        if (CameraManager.Instance != null)
        {
            CameraManager.Instance.UpdateCamera(
                dragonCamera != null
                    ? dragonCamera.name
                    : "Dragon Camera"
            );
        }

        Debug.Log("Player mounted dragon.");
    }

    private void Unmount()
    {
        if (dragonManager.State != DragonManager.DragonState.Mounted ||
            dragonManager.Movement == null ||
            dragonManager.Motor == null ||
            dragonManager.UnmountPoint == null)
        {
            return;
        }

        // Must land before unmounting.
        if (dragonManager.Movement.IsFlying ||
            !dragonManager.Motor.GroundingStatus.IsStableOnGround)
        {
            Debug.Log("Land before unmounting.");
            return;
        }

        Transform point = dragonManager.UnmountPoint;

        Vector3 position = point.position;
        Quaternion rotation = point.rotation;

        if (!dragonManager.SetMounted(false))
            return;

        mounted = false;

        // Reposition player while KCC is still disabled.
        playerMotor.BaseVelocity = Vector3.zero;

        player.SetPositionAndRotation(position, rotation);

        playerMotor.SetPositionAndRotation(position, rotation);

        // Re-enable KCC and synchronize it again.
        playerMotor.enabled = true;

        playerMotor.SetPositionAndRotation(position, rotation);
        playerMotor.BaseVelocity = Vector3.zero;

        //playerMovement.enabled = true;

        // Turn back on the player object and all underlying components.
        player.gameObject.SetActive(true);

        // Switch camera back before the dragon leaves.
        if (CameraManager.Instance != null)
            CameraManager.Instance.UpdateCamera("Character Camera");

        // The dragon now flies away and despawns.
        dragonManager.LeaveAfterUnmount();

        Debug.Log("Player unmounted. Dragon is leaving.");
    }
}

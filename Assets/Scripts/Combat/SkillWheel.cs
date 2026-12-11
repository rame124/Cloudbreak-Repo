
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Unity.Cinemachine;

public class SkillWheel : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("The skill wheel panel inside the Canvas.")]
    [SerializeField] private GameObject wheelPanel;

    // Automatically assigned when the game starts.
    private Image[] skillImages = new Image[5];
    private TMP_Text[] cooldownLabels = new TMP_Text[5];
    [SerializeField] private Color unavailableColor = new Color(0.45f, 0.45f, 0.45f);
    [SerializeField] private float timerRadius = 0.62f;
    [SerializeField] private float timerFontSize = 24f;

    [Header("Selection")]
    [Tooltip("Mouse movement needed to reach the wheel's edge.")]
    [SerializeField] private float mouseRadius = 120f;

    [Tooltip("How far the input must move before selecting a skill.")]
    [SerializeField] private float deadZone = 0.25f;

    [Tooltip("The character camera's input controller.")]
    [SerializeField]
    private CinemachineInputAxisController cameraInput;

    [Header("Abilities")]
    [SerializeField] private DragonMountManager summon;
    [SerializeField] private DragonFireSupport fire;
    [SerializeField] private StoneWallSpell wall;
    [SerializeField] private DefenceSpell ward;
    [SerializeField] private DragonWingSupport wing;

    // Player component references.
    private HealthSystem health;
    private CharacterMovement movement;

    // Input references.
    private InputAction wheelInput;
    private InputDevice openingDevice;

    // Skill wheel information.
    private Vector2 mouseSelection;
    private int selected = -1;
    private bool open;
    private bool cameraWasEnabled;

    private void Awake()
    {
        health = GetComponent<HealthSystem>();
        movement = GetComponent<CharacterMovement>();

        if (wheelPanel != null)
        {
            // Find the images directly inside the wheel panel.
            // The order must match the ability selection.
            skillImages[0] = FindSkillImage("Summon");
            skillImages[1] = FindSkillImage("Fire");
            skillImages[2] = FindSkillImage("Wall");
            skillImages[3] = FindSkillImage("Ward");
            skillImages[4] = FindSkillImage("Wing");

            CreateCooldownLabels();

            // Reset all the colors.
            UpdateHighlight();

            // Hide the wheel when the game starts.
            wheelPanel.SetActive(false);
        }
        else
        {
            Debug.LogError("Skill Wheel Panel is not assigned.");
        }
    }

    // Find an image using its GameObject name.
    private Image FindSkillImage(string skillName)
    {
        Transform child = wheelPanel.transform.Find(skillName);

        if (child == null)
        {
            Debug.LogError("Missing skill object: " + skillName);
            return null;
        }

        Image image = child.GetComponent<Image>();

        if (image == null)
        {
            Debug.LogError("Missing Image component: " + skillName);
        }

        return image;
    }

    private void OnEnable()
    {
        // Find the skill wheel input action.
        wheelInput = InputSystem.actions?.FindAction("SkillWheel");

        if (wheelInput != null)
        {
            wheelInput.performed += OpenWheel;
            wheelInput.canceled += ReleaseWheel;
        }
        else
        {
            Debug.LogWarning("SkillWheel action is missing.");
        }
    }

    private void OnDisable()
    {
        // Remove input subscriptions.
        if (wheelInput != null)
        {
            wheelInput.performed -= OpenWheel;
            wheelInput.canceled -= ReleaseWheel;
        }

        CloseWheel();
    }

    // Check if the player is allowed to use the wheel.
    private bool CanUseWheel()
    {
        return Time.timeScale > 0f &&
            (health == null || !health.IsDead) &&
            (movement == null || movement.isActiveAndEnabled);
    }

    // Open the wheel when the player presses the button.
    private void OpenWheel(InputAction.CallbackContext context)
    {
        if (open || !CanUseWheel() || wheelPanel == null)
            return;

        // Remember which device opened the wheel.
        openingDevice = context.control.device;

        // Start the selection in the center.
        mouseSelection = Vector2.zero;
        selected = -1;
        open = true;

        // Disable camera rotation while selecting a skill.
        if (cameraInput != null)
        {
            cameraWasEnabled = cameraInput.enabled;
            cameraInput.enabled = false;
        }

        // Display the skill wheel.
        wheelPanel.SetActive(true);

        UpdateHighlight();
    }

    private void Update()
    {
        // Only check selection while the wheel is open.
        if (!open)
            return;

        // Close the wheel if the player dies or pauses.
        if (!CanUseWheel())
        {
            CloseWheel();
            return;
        }

        Vector2 direction = Vector2.zero;

        // Read controller input.
        if (openingDevice is Gamepad gamepad)
        {
            direction = gamepad.rightStick.ReadValue();
        }

        // Read mouse input.
        else if (Mouse.current != null)
        {
            mouseSelection += Mouse.current.delta.ReadValue();

            float radius = Mathf.Max(1f, mouseRadius);

            // Prevent the selection from moving too far.
            mouseSelection = Vector2.ClampMagnitude(
                mouseSelection,
                radius
            );

            direction = mouseSelection / radius;
        }

        // Default to no selected ability.
        selected = -1;

        // Only select an ability outside the dead zone.
        if (direction.magnitude >= Mathf.Max(0.01f, deadZone))
        {
            // Calculate the angle of the selection.
            // Up is zero degrees.
            float angle = Mathf.Atan2(
                direction.x,
                direction.y
            ) * Mathf.Rad2Deg;

            // Divide the wheel into five 72-degree sections.
            selected = Mathf.FloorToInt(
                (angle + 360f + 36f) / 72f
            ) % 5;
        }

        // Update the colors based on the current selection.
        UpdateHighlight();
    }

    // Create timer text above the existing wheel artwork.
    private void CreateCooldownLabels()
    {
        for (int i = 0; i < cooldownLabels.Length; i++)
        {
            GameObject label = new GameObject("Cooldown_" + i, typeof(RectTransform));
            label.transform.SetParent(wheelPanel.transform, false);
            TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
            text.fontSize = timerFontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            float angle = i * 72f * Mathf.Deg2Rad;
            Vector2 offset = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * timerRadius * 0.5f;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f) + offset;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(100f, 42f);
            cooldownLabels[i] = text;
        }
    }

    private float GetCooldown(int skill)
    {
        if (skill == 2) return wall != null ? wall.CooldownRemaining : 0f;
        if (skill == 3) return ward != null ? ward.CooldownRemaining : 0f;
        DragonManager dragon = DragonManager.Instance;
        return dragon != null ? dragon.CooldownRemaining : 0f;
    }

    private bool CanSelectSkill(int skill)
    {
        if (skill < 0 || skill >= 5 || GetCooldown(skill) > 0f) return false;
        if (skill == 2) return wall != null && !wall.IsCasting && wall.HasEnoughMana;
        if (skill == 3) return ward != null && ward.HasEnoughMana;
        DragonManager dragon = DragonManager.Instance;
        if (dragon == null) return false;
        if (skill == 0) return summon != null && dragon.CanSummon;
        if (skill == 1) return fire != null && dragon.CanFireSupport;
        return wing != null && dragon.CanWingSupport;
    }

    // Grey takes priority over the normal selected color.
    private void UpdateHighlight()
    {
        for (int i = 0; i < skillImages.Length; i++)
        {
            Image image = skillImages[i];
            if (image != null)
            {
                image.canvasRenderer.SetColor(Color.white);
                image.color = !CanSelectSkill(i) ? unavailableColor :
                    (i == selected ? Color.tan : Color.white);
            }

            if (cooldownLabels[i] != null)
            {
                float remaining = GetCooldown(i);
                cooldownLabels[i].text = remaining > 0f ?
                    Mathf.CeilToInt(remaining).ToString() + "s" : "";
            }
        }
    }

    // Cast the selected ability when the button is released.
    private void ReleaseWheel(InputAction.CallbackContext context)
    {
        if (!open)
            return;

        // Remember the selected ability before closing.
        int skill = selected;

        bool cast = CanUseWheel() && wheelInput.enabled && CanSelectSkill(skill);

        // Hide the wheel and restore camera controls.
        CloseWheel();

        if (!cast)
            return;

        // Activate the selected ability.
        switch (skill)
        {
            // Summon Dragon.
            case 0:
                if (summon != null)
                    summon.SummonDragon();
                break;

            // Dragon Fire Support.
            case 1:
                if (fire != null)
                    fire.CastFireSupport();
                break;

            // Stone Wall.
            case 2:
                if (wall != null)
                    wall.CastStoneWall();
                break;

            // Defence Ward.
            case 3:
                if (ward != null)
                    ward.CastWard();
                break;

            // Dragon Wing Support.
            case 4:
                if (wing != null)
                    wing.CastWingSupport();
                break;
        }
    }

    // Close the skill wheel without casting an ability.
    private void CloseWheel()
    {
        if (!open)
            return;

        open = false;
        selected = -1;
        mouseSelection = Vector2.zero;

        // Reset the highlight for the next time it opens.
        UpdateHighlight();

        // Hide the skill wheel.
        if (wheelPanel != null)
            wheelPanel.SetActive(false);

        // Restore the camera's previous input state.
        if (cameraInput != null)
            cameraInput.enabled = cameraWasEnabled;
    }
}

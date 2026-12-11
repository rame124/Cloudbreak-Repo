using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(1000)]
public class HarpoonPrompt : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DragonMovement dragon;
    [SerializeField] private Transform shootHere;
    [SerializeField] private RectTransform prompt;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Transform player;

    [Header("Harpoon Button Images")]
    [SerializeField] private Image promptImage;
    [SerializeField] private Sprite mouseSprite;
    [SerializeField] private Sprite controllerSprite;

    [Header("Mount Button Images")]
    [SerializeField] private Sprite mountMouseSprite;
    [SerializeField] private Sprite mountControllerSprite;

    [Header("Skill Wheel Button Images")]
    [SerializeField] private Sprite skillWheelMouseSprite;
    [SerializeField] private Sprite skillWheelControllerSprite;

    [Header("Settings")]
    [SerializeField] private Vector3 offset =
        new Vector3(0, 2f, 0);

    [SerializeField] private Vector3 mountOffset =
        new Vector3(0, 3f, 0);

    [SerializeField] private Vector3 skillWheelOffset =
        new Vector3(0, 2.5f, 0);

    [Header("Smoothing")]
    [SerializeField] private float smoothTime = 0.2f;
    [SerializeField] private float fadeSpeed = 8f;

    private Vector2 promptVelocity;
    private CanvasGroup canvasGroup;

    private enum PromptType
    {
        None,
        Harpoon,
        Mount,
        SkillWheel
    }

    private PromptType tutorialPrompt = PromptType.None;
    private PromptType currentPrompt = PromptType.None;

    private void Start()
    {
        canvasGroup = prompt.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup =
                prompt.gameObject.AddComponent<CanvasGroup>();
        }

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        prompt.gameObject.SetActive(false);
    }

    // Called by the Tutorial Manager.
    public void ShowMountPrompt()
    {
        tutorialPrompt = PromptType.Mount;
    }

    // Called by the Tutorial Manager.
    public void ShowSkillWheelPrompt()
    {
        tutorialPrompt = PromptType.SkillWheel;
    }

    // Hide the mount prompt.
    public void HideMountPrompt()
    {
        if (tutorialPrompt == PromptType.Mount)
        {
            tutorialPrompt = PromptType.None;
        }
    }

    // Hide the skill wheel prompt.
    public void HideSkillWheelPrompt()
    {
        if (tutorialPrompt == PromptType.SkillWheel)
        {
            tutorialPrompt = PromptType.None;
        }
    }

    // Hide any active tutorial prompt.
    public void HideTutorialPrompt()
    {
        tutorialPrompt = PromptType.None;
    }

    private void LateUpdate()
    {
        if (DragonManager.Instance != null &&
            DragonManager.Instance.Dragon != null)
        {
            DragonMovement activeDragon =
                DragonManager.Instance.Dragon.GetComponent<DragonMovement>();

            if (activeDragon != null)
                dragon = activeDragon;
        }

        Camera cam = Camera.main;

        if (cam == null || canvasGroup == null)
            return;

        // Harpoon prompts take priority over tutorial prompts.
        PromptType nextPrompt = tutorialPrompt;

        if (dragon != null && dragon.HasHarpoon)
        {
            nextPrompt = PromptType.Harpoon;
        }

        // Fade out if there is nothing to display.
        if (nextPrompt == PromptType.None)
        {
            FadeOut();
            return;
        }

        bool usingController =
            InputController.CurrentControlScheme ==
            InputController.ControlScheme.Gamepad;

        Transform target = null;
        Vector3 targetOffset = Vector3.zero;

        // Choose the correct image and position.
        switch (nextPrompt)
        {
            case PromptType.Harpoon:

                target = shootHere != null &&
                    shootHere.IsChildOf(dragon.transform)
                    ? shootHere
                    : dragon.transform;

                targetOffset = offset;

                promptImage.sprite = usingController
                    ? controllerSprite
                    : mouseSprite;

                break;

            case PromptType.Mount:

                target = shootHere;
                targetOffset = mountOffset;

                promptImage.sprite = usingController
                    ? mountControllerSprite
                    : mountMouseSprite;

                break;

            case PromptType.SkillWheel:

                target = player;
                targetOffset = skillWheelOffset;

                promptImage.sprite = usingController
                    ? skillWheelControllerSprite
                    : skillWheelMouseSprite;

                break;
        }

        if (target == null || promptImage.sprite == null)
        {
            FadeOut();
            return;
        }

        // Convert the target position to a screen position.
        Vector3 worldPosition = target.position + targetOffset;

        Vector3 screenPosition =
            cam.WorldToScreenPoint(worldPosition);

        // Hide the prompt behind the camera.
        if (screenPosition.z <= 0)
        {
            HideImmediately();
            return;
        }

        RectTransform canvasRect =
            canvas.transform as RectTransform;

        Vector2 targetPosition;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            null,
            out targetPosition
        );

        // Reset the position when showing a different prompt.
        if (!prompt.gameObject.activeSelf ||
            currentPrompt != nextPrompt)
        {
            prompt.anchoredPosition = targetPosition;
            promptVelocity = Vector2.zero;

            canvasGroup.alpha = 0f;

            prompt.gameObject.SetActive(true);

            currentPrompt = nextPrompt;
        }

        // Smoothly follow the target.
        prompt.anchoredPosition = Vector2.SmoothDamp(
            prompt.anchoredPosition,
            targetPosition,
            ref promptVelocity,
            smoothTime
        );

        // Fade the image in.
        canvasGroup.alpha = Mathf.MoveTowards(
            canvasGroup.alpha,
            1f,
            fadeSpeed * Time.deltaTime
        );
    }

    private void FadeOut()
    {
        canvasGroup.alpha = Mathf.MoveTowards(
            canvasGroup.alpha,
            0f,
            fadeSpeed * Time.deltaTime
        );

        if (canvasGroup.alpha <= 0f)
        {
            HideImmediately();
        }
    }

    private void HideImmediately()
    {
        canvasGroup.alpha = 0f;
        promptVelocity = Vector2.zero;
        currentPrompt = PromptType.None;

        prompt.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        if (prompt != null)
        {
            prompt.gameObject.SetActive(false);
        }

        promptVelocity = Vector2.zero;
        currentPrompt = PromptType.None;
    }
}
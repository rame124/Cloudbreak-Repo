
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(ManaSystem))]
public class DefenceSpell : MonoBehaviour
{
    [Header("Spell Settings")]
    [Tooltip("How long the defence buff lasts.")]
    [SerializeField] private float duration = 30f;

    [Tooltip("Amount of damage reduced. 0.5 means 50%.")]
    [Range(0f, 1f)]
    [SerializeField] private float damageReduction = 0.5f;

    [Header("VFX")]
    [Tooltip("The aura effect that appears around the player.")]
    [SerializeField] private GameObject auraPrefab;

    [Tooltip("Where the aura should appear on the player.")]
    [SerializeField] private Transform auraPosition;

    [Header("Mana and Cooldown")]
    [SerializeField] private float manaCost = 10f;
    [SerializeField] private float cooldown = 30f;
    private float readyTime;
    private ManaSystem mana;
    public float CooldownRemaining => Mathf.Max(0f, readyTime - Time.time);
    public bool HasEnoughMana => mana != null && mana.HasMana(manaCost);

    private HealthSystem health;
    private InputAction spellInput;

    private GameObject activeAura;
    private Coroutine spellRoutine;
    
    [SerializeField] private GameObject SFX;

    private void Awake()
    {
        health = GetComponent<HealthSystem>();
        mana = GetComponent<ManaSystem>();

        // Use the player's transform if no position is assigned.
        if (auraPosition == null)
            auraPosition = transform;
    }

    private void OnEnable()
    {
        spellInput = InputSystem.actions?.FindAction("DefenceSpell");

        if (spellInput != null)
            spellInput.performed += CastSpell;
    }

    private void OnDisable()
    {
        if (spellInput != null)
            spellInput.performed -= CastSpell;

        EndSpell();
    }

    private void CastSpell(InputAction.CallbackContext context)
    {
        CastWard();
    }

    // Called by the skill wheel or the original input action.
    public void CastWard()
    {
        if (!isActiveAndEnabled)
            return;

        if (health == null || health.IsDead)
            return;

        if (CooldownRemaining > 0f || mana == null || !mana.TrySpendMana(manaCost))
            return;

        readyTime = Time.time + Mathf.Max(0f, cooldown);

        // Casting again refreshes the spell duration.
        if (spellRoutine != null)
            StopCoroutine(spellRoutine);

        spellRoutine = StartCoroutine(ActivateSpell());
    }

    private IEnumerator ActivateSpell()
    {
        // Give the player damage resistance.
        health.SetDamageReduction(damageReduction);

        // Create the aura only if one does not already exist.
        if (activeAura == null && auraPrefab != null)
        {
            activeAura = Instantiate(
                auraPrefab,
                auraPosition.position,
                auraPosition.rotation,
                auraPosition
            );

            // Center the aura on its parent.
            activeAura.transform.localPosition = Vector3.zero;
            activeAura.transform.localRotation = Quaternion.identity;
        }
        Instantiate(
            SFX,
            auraPosition.position,
            Quaternion.identity
        );

        Debug.Log("Defence spell activated!");

        // Wait for the buff to expire.
        yield return new WaitForSeconds(duration);

        EndSpell();
    }

    private void EndSpell()
    {
        if (spellRoutine != null)
        {
            StopCoroutine(spellRoutine);
            spellRoutine = null;
        }

        // Remove damage resistance.
        if (health != null)
            health.ResetDamageReduction();

        // Remove the aura effect.
        if (activeAura != null)
        {
            Destroy(activeAura);
            activeAura = null;
        }
    }
}

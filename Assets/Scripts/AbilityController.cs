using UnityEngine;

public class AbilityController : MonoBehaviour
{
    [SerializeField] private AbilityData[] abilities;

    // Tracks elapsed time since each ability was last used.
    private float[] _cooldownTimers;

    private HealthSystem _healthSystem;

    private Animator _animator;


    void Awake()
    {
        _healthSystem = GetComponent<HealthSystem>();
        _animator     = GetComponent<Animator>();

        int count = abilities != null ? abilities.Length : 0;
        _cooldownTimers = new float[count];

        // Pre-fill timers so all abilities are immediately usable on spawn.
        for (int i = 0; i < count; i++)
        {
            _cooldownTimers[i] = abilities[i] != null ? abilities[i].cooldown : 0f;
        }
    }

    void Update()
    {
        if (_cooldownTimers == null) return;

        for (int i = 0; i < _cooldownTimers.Length; i++)
        {
            if (!IsValidIndex(i)) continue;
            if (_cooldownTimers[i] < abilities[i].cooldown)
            {
                _cooldownTimers[i] += Time.deltaTime;
            }
        }
    }

    public bool UseAbility(int index, GameObject target)
    {
        if (!IsReady(index)) return false;

        AbilityData ability = abilities[index];

        // Resource check — only enforced when a HealthSystem is present (i.e. the Player).
        // Enemies do not have a HealthSystem; costs are silently skipped.
        if (_healthSystem != null)
        {
            if (ability.manaCost > 0f && !_healthSystem.TryUseMana(ability.manaCost))
            {
                Debug.Log($"[Ability] {gameObject.name} failed to use {ability.abilityName} - insufficient mana.");
                return false;
            }

            if (ability.staminaCost > 0f && !_healthSystem.TryUseStamina(ability.staminaCost))
            {
                Debug.Log($"[Ability] {gameObject.name} failed to use {ability.abilityName} - insufficient stamina.");
                return false;
            }
        }

        // Reset cooldown timer immediately to prevent double-firing.
        _cooldownTimers[index] = 0f;

        // Trigger animation (e.g. "dashStep", "flashStep") if specified.
        if (_animator != null && !string.IsNullOrEmpty(ability.animationTriggerName))
        {
            _animator.SetTrigger(ability.animationTriggerName);
        }

        // Log ability usage
        string targetInfo = target != null ? $"on {target.name}" : "with no target";
        string costInfo = "";
        if (ability.manaCost > 0f || ability.staminaCost > 0f)
        {
            costInfo = $" (Mana: {ability.manaCost}, Stamina: {ability.staminaCost})";
        }
        Debug.Log($"[Ability] {gameObject.name} used {ability.abilityName} {targetInfo}{costInfo}");

        // Dispatch to the concrete AbilityData implementation (Strategy pattern).
        ability.Execute(gameObject, target);

        return true;
    }

    public bool IsReady(int index)
    {
        if (!IsValidIndex(index)) return false;
        return _cooldownTimers[index] >= abilities[index].cooldown;
    }


    public float GetCooldownNormalized(int index)
    {
        if (!IsValidIndex(index)) return 1f;
        return Mathf.Clamp01(_cooldownTimers[index] / abilities[index].cooldown);
    }

    public int AbilityCount => abilities != null ? abilities.Length : 0;

    /// <summary>Returns the AbilityData in the given slot, or null if empty/invalid.</summary>
    public AbilityData GetAbility(int index)
    {
        if (!IsValidIndex(index)) return null;
        return abilities[index];
    }

    /// <summary>Returns a copy of the abilities array (may contain nulls for empty slots).</summary>
    public AbilityData[] GetAbilities() => abilities;

    /// <summary>
    /// Assigns an ability to a slot at runtime. Used by PlayerAbilityInventory when
    /// the player equips/unequips abilities from the inventory screen.
    /// Passing null clears the slot.
    /// </summary>
    public void SetAbility(int index, AbilityData ability)
    {
        if (abilities == null || index < 0 || index >= abilities.Length) return;
        abilities[index] = ability;
        // Reset timer so equipped ability starts ready.
        if (ability != null)
            _cooldownTimers[index] = ability.cooldown;
        else
            _cooldownTimers[index] = 0f;
    }

    // -------------------------------------------------------------------------
    // PRIVATE HELPERS
    // -------------------------------------------------------------------------

    private bool IsValidIndex(int index)
    {
        return abilities    != null
            && index        >= 0
            && index        < abilities.Length
            && abilities[index] != null;
    }
}

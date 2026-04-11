using UnityEngine;


// Abstract ScriptableObject that defines an ability using the Strategy pattern.
// Each concrete subclass (DashStepData, FlashStepData, etc.) implements Execute()
// with its own behaviour - AbilityController calls Execute() without knowing the type.
public abstract class AbilityData : ScriptableObject
{
    [Header("Ability Info")]
    public string abilityName = "New Ability";
    [TextArea] public string description;
    public Sprite icon;

    [Tooltip("Time in seconds before this ability can be used again.")]
    public float cooldown = 5f;

    [Header("Unlock Requirement")]
    [Tooltip("Stat name required to unlock via leveling: Strength, Agility, Intelligence, Vitality. Leave empty for no requirement.")]
    public string requiredStatName;
    [Tooltip("Minimum stat value needed to unlock. 0 = no requirement.")]
    public int requiredStatLevel;

    [Header("Resource Cost")]
    [Tooltip("Mana cost deducted via HealthSystem.TryUseMana(). Set to 0 to skip mana check.")]
    public float manaCost = 0f;

    [Tooltip("Stamina cost deducted via HealthSystem.TryUseStamina(). Set to 0 to skip stamina check.")]
    public float staminaCost = 0f;

    [Header("VFX & Animation")]
    [Tooltip("Primary VFX prefab (e.g. departure flash). Must have a ParticleSystem component.")]
    public GameObject vfxPrefab;

    [Tooltip("Animator trigger name to fire when this ability activates. Must match a trigger in the entity's Animator Controller.")]
    public string animationTriggerName;

    [Header("Audio")]
    [Tooltip("Sound clip played when this ability is activated.")]
    public AudioClip castClip;

    public abstract void Execute(GameObject caster, GameObject target);

    protected void PlayCastSound(Vector3 position)
    {
        if (castClip != null) AudioSource.PlayClipAtPoint(castClip, position);
    }


    protected void SpawnVFX(Vector3 position, Quaternion rotation)
    {
        SpawnVFX(vfxPrefab, position, rotation);
    }
    protected void SpawnVFX(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return;

        GameObject instance = Object.Instantiate(prefab, position, rotation);

        if (instance.GetComponent<ParticleSystem>() != null &&
            instance.GetComponent<AutoDestroyVFX>() == null)
        {
            instance.AddComponent<AutoDestroyVFX>();
        }
    }
}

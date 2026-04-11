using UnityEngine;


// Coats the player's weapon with poison for a limited duration.
// DPS is derived from the weapon's current total damage (67%) rather than a fixed value,
// so it stays relevant as the player upgrades their weapon.
[CreateAssetMenu(fileName = "PoisonBuffData", menuName = "Abilities/Poison Buff")]
public class PoisonBuffData : AbilityData
{
    [Header("Buff Settings")]
    [Tooltip("How many seconds the weapon stays coated.")]
    public float buffDuration = 8f;

    [Header("Poison Effect")]
    [Tooltip("Damage per second dealt to the poisoned enemy.")]
    public float poisonDamagePerSecond = 5f;

    [Tooltip("How long the DoT lasts on each enemy hit while the buff is active.")]
    public float poisonEffectDuration = 4f;

    [Header("Weapon VFX")]
    [Tooltip("Spawned and parented to the DamageDealer (sword) for the buff duration.")]
    public GameObject weaponVfxPrefab;

    public override void Execute(GameObject caster, GameObject target)
    {
        PoisonBuff buff = caster.GetComponent<PoisonBuff>();
        if (buff == null)
            buff = caster.AddComponent<PoisonBuff>();

        // Find the sword's DamageDealer to attach the VFX to and derive poison DPS.
        DamageDealer dd = caster.GetComponentInChildren<DamageDealer>();
        Transform weaponTransform = dd != null ? dd.transform : caster.transform;
        float dps = dd != null ? dd.GetTotalDamage() * 0.67f : poisonDamagePerSecond;

        buff.Activate(buffDuration, dps, poisonEffectDuration, weaponVfxPrefab, weaponTransform);

        // Activation burst VFX (one-shot).
        if (vfxPrefab != null)
            SpawnVFX(caster.transform.position, caster.transform.rotation);
    }
}

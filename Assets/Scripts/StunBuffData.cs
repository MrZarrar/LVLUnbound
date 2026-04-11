using UnityEngine;


// Enchants the player's weapon to slow enemies on hit.
// The slow is applied via SlowEffect, which delegates to Enemy.ApplySlowdown().
[CreateAssetMenu(fileName = "StunBuffData", menuName = "Abilities/Stun Buff")]
public class StunBuffData : AbilityData
{
    [Header("Buff Settings")]
    [Tooltip("How many seconds the weapon stays enchanted.")]
    public float buffDuration = 8f;

    [Header("Slow Effect")]
    [Tooltip("Fraction of movement speed removed (0 = no slow, 1 = full stop). 0.5 = half speed.")]
    [Range(0f, 1f)]
    public float slowAmount = 0.5f;

    [Tooltip("How long the slow lasts on each enemy hit while the buff is active.")]
    public float slowEffectDuration = 3f;

    [Header("Weapon VFX")]
    [Tooltip("Spawned and parented to the DamageDealer (sword) for the buff duration.")]
    public GameObject weaponVfxPrefab;

    public override void Execute(GameObject caster, GameObject target)
    {
        StunBuff buff = caster.GetComponent<StunBuff>();
        if (buff == null)
            buff = caster.AddComponent<StunBuff>();

        DamageDealer dd = caster.GetComponentInChildren<DamageDealer>();
        Transform weaponTransform = dd != null ? dd.transform : caster.transform;

        buff.Activate(buffDuration, slowAmount, slowEffectDuration, weaponVfxPrefab, weaponTransform);

        if (vfxPrefab != null)
            SpawnVFX(caster.transform.position, caster.transform.rotation);
    }
}

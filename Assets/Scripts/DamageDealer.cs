using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
// Trigger-based melee hitbox on the player's weapon.
// The hitbox is disabled by default and only enabled during the active swing window
// via animation events calling StartDealDamage / EndDealDamage.
public class DamageDealer : MonoBehaviour
{
    private WeaponData weaponData;

    private Collider hitboxCollider;
    private List<Collider> collidersAlreadyHit = new List<Collider>();
    
    private float totalDamage;

    void Start()
    {
        hitboxCollider = GetComponent<Collider>();
        hitboxCollider.isTrigger = true;
        hitboxCollider.enabled = false;
        
    }

    public void StartDealDamage()
    {
        collidersAlreadyHit.Clear();
        hitboxCollider.enabled = true;
        AudioManager.Instance?.PlaySwordSwing(transform.position);

        if (weaponData != null && weaponData.slashVFX != null)
        {
            GameObject vfx = Instantiate(weaponData.slashVFX, transform.position, transform.rotation);
            vfx.transform.SetParent(transform);
            vfx.transform.localPosition = Vector3.zero;
            Destroy(vfx, weaponData.vfxDuration);
        }
    }

    public void EndDealDamage()
    {
        hitboxCollider.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy") && !collidersAlreadyHit.Contains(other))
        {
            collidersAlreadyHit.Add(other);

            if (other.TryGetComponent(out Enemy enemy))
            {
                Vector3 hitPoint = other.ClosestPoint(transform.position);

                enemy.TakeDamage(totalDamage);
                enemy.HitVFX(hitPoint);
                AudioManager.Instance?.PlaySwordHit(hitPoint);

                // Apply poison DoT if the player has an active PoisonBuff.
                PoisonBuff poisonBuff = GetComponentInParent<PoisonBuff>();
                if (poisonBuff != null && poisonBuff.IsActive)
                {
                    PoisonEffect effect = other.GetComponent<PoisonEffect>()
                                      ?? other.gameObject.AddComponent<PoisonEffect>();
                    effect.Apply(poisonBuff.DamagePerSecond, poisonBuff.EffectDuration);
                }

                // Apply movement slow if the player has an active StunBuff.
                StunBuff stunBuff = GetComponentInParent<StunBuff>();
                if (stunBuff != null && stunBuff.IsActive)
                {
                    SlowEffect slow = other.GetComponent<SlowEffect>()
                                   ?? other.gameObject.AddComponent<SlowEffect>();
                    slow.Apply(stunBuff.SlowAmount, stunBuff.EffectDuration);
                }

            }
        }
    }

    public void SetWeaponData(WeaponData data)
    {
        weaponData = data;
    }

    public void UpdateDamage(float strengthBonus)
    {
        float baseWeaponDamage = weaponData != null ? weaponData.baseWeaponDamage : 0f;

        if (strengthBonus < 0f)
        {
            totalDamage = baseWeaponDamage * strengthBonus;
        }
        else
        {
            totalDamage = baseWeaponDamage + strengthBonus;
        }

    }

    public float GetBaseSwingSpeed()
    {
        return weaponData != null ? weaponData.baseSwingSpeed : 1f;
    }

    public float GetTotalDamage()
    {
        return totalDamage;
    }
}
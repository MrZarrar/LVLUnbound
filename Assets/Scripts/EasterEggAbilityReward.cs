using UnityEngine;

public class EasterEggAbilityReward : MonoBehaviour
{
    [Tooltip("The ability the player receives when they hit this object with a mana blast.")]
    [SerializeField] private AbilityData rewardAbility;

    [Tooltip("Optional VFX spawned at this object's position on activation.")]
    [SerializeField] private GameObject rewardVFX;

    [Tooltip("Optional sound played when the reward is granted.")]
    [SerializeField] private AudioClip rewardSound;

    private bool _triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (_triggered) return;

        // Only react to projectiles (mana blast)
        if (other.GetComponent<Projectiles>() == null) return;

        if (rewardAbility == null)
        {
            Debug.LogWarning("[EasterEgg] No reward ability assigned!", this);
            return;
        }

        PlayerAbilityInventory inventory = FindFirstObjectByType<PlayerAbilityInventory>();
        AbilityController controller = FindFirstObjectByType<AbilityController>();

        if (inventory == null || controller == null)
        {
            Debug.LogWarning("[EasterEgg] Could not find PlayerAbilityInventory or AbilityController.");
            return;
        }

        _triggered = true;

        // Grant ownership first, then equip
        inventory.AcquireAbility(rewardAbility);

        // Find first empty slot; fall back to slot 0 if all are full
        int targetSlot = 0;
        for (int i = 0; i < controller.AbilityCount; i++)
        {
            if (controller.GetAbility(i) == null)
            {
                targetSlot = i;
                break;
            }
        }

        inventory.EquipAbility(targetSlot, rewardAbility);

        Debug.Log($"[EasterEgg] Secret found! Granted '{rewardAbility.abilityName}' to slot {targetSlot}.");

        if (rewardVFX != null)
            Instantiate(rewardVFX, transform.position, Quaternion.identity);

        if (rewardSound != null)
            AudioSource.PlayClipAtPoint(rewardSound, controller.transform.position);

        SphereCollider col = GetComponent<SphereCollider>();
        if (col != null)
            col.enabled = false;
    }
}

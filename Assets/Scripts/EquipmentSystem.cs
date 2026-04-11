using UnityEngine;

// Instantiates the physical weapon model in either the hand or sheath slot.
// Responds to PlayerWeaponInventory.OnWeaponEquipped to swap models at runtime.
public class EquipmentSystem : MonoBehaviour
{
    [SerializeField] GameObject weaponHolder;
    [SerializeField] GameObject weaponSheath;

    GameObject currentWeaponInHand;
    GameObject currentWeaponInSheath;

    private PlayerStats playerStats;
    private PlayerWeaponInventory weaponInventory;

    void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
        weaponInventory = GetComponent<PlayerWeaponInventory>();
        weaponInventory.OnWeaponEquipped += OnWeaponEquippedHandler;
    }

    private void OnWeaponEquippedHandler(WeaponData data)
    {
        bool wasInHand = currentWeaponInHand != null;

        if (currentWeaponInSheath != null) Destroy(currentWeaponInSheath);
        if (currentWeaponInHand  != null) Destroy(currentWeaponInHand);

        if (wasInHand)
        {
            currentWeaponInHand = Instantiate(data.weaponPrefab, weaponHolder.transform);
            ApplyWeaponStats(currentWeaponInHand, data);
            playerStats.SetActiveWeapon(currentWeaponInHand.GetComponentInChildren<DamageDealer>());
        }
        else
        {
            currentWeaponInSheath = Instantiate(data.weaponPrefab, weaponSheath.transform);
            ApplyWeaponStats(currentWeaponInSheath, data);
            playerStats.SetActiveWeapon(currentWeaponInSheath.GetComponentInChildren<DamageDealer>());
        }
    }

    public void DrawWeapon()
    {
        WeaponData data = weaponInventory.equippedWeapon;
        if (data == null) return;

        if (currentWeaponInHand != null) Destroy(currentWeaponInHand);
        currentWeaponInHand = Instantiate(data.weaponPrefab, weaponHolder.transform);
        ApplyWeaponStats(currentWeaponInHand, data);
        Destroy(currentWeaponInSheath);

        playerStats.SetActiveWeapon(currentWeaponInHand.GetComponentInChildren<DamageDealer>());
    }

    public void SheathWeapon()
    {
        WeaponData data = weaponInventory.equippedWeapon;
        if (data == null) return;

        if (currentWeaponInSheath != null) Destroy(currentWeaponInSheath);
        currentWeaponInSheath = Instantiate(data.weaponPrefab, weaponSheath.transform);
        ApplyWeaponStats(currentWeaponInSheath, data);
        Destroy(currentWeaponInHand);

        playerStats.SetActiveWeapon(currentWeaponInSheath.GetComponentInChildren<DamageDealer>());
    }

    public void StartDealDamage()
    {
        currentWeaponInHand.GetComponentInChildren<DamageDealer>().StartDealDamage();
    }

    public void EndDealDamage()
    {
        currentWeaponInHand.GetComponentInChildren<DamageDealer>().EndDealDamage();
    }

    private void ApplyWeaponStats(GameObject instance, WeaponData data)
    {
        DamageDealer dd = instance.GetComponentInChildren<DamageDealer>();
        if (dd != null)
            dd.SetWeaponData(data);
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

// Tracks owned weapons and fires events when the equipped weapon changes.
// EquipmentSystem listens to OnWeaponEquipped to swap the physical weapon model.
public class PlayerWeaponInventory : MonoBehaviour
{
    [SerializeField] private WeaponData startingWeapon;

    [Tooltip("Every weapon that can appear in the game. Used for name-based save/load lookup.")]
    [SerializeField] private WeaponData[] weaponRegistry;

    public WeaponData equippedWeapon { get; private set; }
    private readonly List<WeaponData> ownedWeapons = new List<WeaponData>();
    public IReadOnlyList<WeaponData> OwnedWeapons => ownedWeapons;

    public event Action<WeaponData> OnWeaponEquipped;
    public event Action OnWeaponInventoryChanged;

    void Start()
    {
        if (startingWeapon != null)
        {
            AcquireWeapon(startingWeapon);
            EquipWeapon(startingWeapon);
        }
    }

    public void AcquireWeapon(WeaponData weapon)
    {
        if (weapon == null) return;
        if (ownedWeapons.Contains(weapon)) return; // Duplicate — silently ignored
        ownedWeapons.Add(weapon);
        OnWeaponInventoryChanged?.Invoke();
    }

    public void EquipWeapon(WeaponData weapon)
    {
        if (weapon == null || !ownedWeapons.Contains(weapon)) return;
        equippedWeapon = weapon;
        OnWeaponEquipped?.Invoke(weapon);
        OnWeaponInventoryChanged?.Invoke();
    }

    public WeaponSaveData SaveWeaponInventory()
    {
        WeaponSaveData data = new WeaponSaveData();
        data.equippedWeaponName = equippedWeapon != null ? equippedWeapon.weaponName : null;
        foreach (WeaponData w in ownedWeapons)
            if (w != null) data.ownedWeaponNames.Add(w.weaponName);
        return data;
    }

    public void LoadWeaponInventory(WeaponSaveData data)
    {
        if (data == null || weaponRegistry == null) return;

        ownedWeapons.Clear();
        equippedWeapon = null;

        foreach (string name in data.ownedWeaponNames)
        {
            WeaponData found = FindInRegistry(name);
            if (found != null) ownedWeapons.Add(found);
        }

        if (!string.IsNullOrEmpty(data.equippedWeaponName))
        {
            WeaponData toEquip = FindInRegistry(data.equippedWeaponName);
            if (toEquip != null) EquipWeapon(toEquip);
        }

        OnWeaponInventoryChanged?.Invoke();
    }

    public void ResetToDefaults()
    {
        ownedWeapons.Clear();
        equippedWeapon = null;
        if (startingWeapon != null)
        {
            AcquireWeapon(startingWeapon);
            EquipWeapon(startingWeapon);
        }
        OnWeaponInventoryChanged?.Invoke();
    }

    private WeaponData FindInRegistry(string weaponName)
    {
        if (weaponRegistry == null) return null;
        foreach (WeaponData w in weaponRegistry)
            if (w != null && w.weaponName == weaponName) return w;
        return null;
    }
}

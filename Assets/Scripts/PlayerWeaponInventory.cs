using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerWeaponInventory : MonoBehaviour
{
    [SerializeField] private WeaponData startingWeapon;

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
}

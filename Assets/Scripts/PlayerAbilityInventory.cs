using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PlayerInventoryData
{
    public List<string> ownedAbilityNames = new List<string>();
    public string[] equippedSlotNames = new string[4];
}

public class PlayerAbilityInventory : MonoBehaviour
{
    [Tooltip("Every ability that can appear in the game. Used for name-based save/load lookup.")]
    [SerializeField] private AbilityData[] abilityRegistry;

    [Tooltip("Abilities the player starts with pre-equipped (optional).")]
    [SerializeField] private AbilityData[] startingAbilities;

    private List<AbilityData> ownedAbilities = new List<AbilityData>();
    private AbilityController abilityController;

    /// <summary>Fired whenever owned abilities or equipped slots change. UI subscribes to this.</summary>
    public event Action OnInventoryChanged;

    public IReadOnlyList<AbilityData> OwnedAbilities => ownedAbilities;
    public IReadOnlyList<AbilityData> AllAbilities => abilityRegistry;

    void Awake()
    {
        abilityController = GetComponent<AbilityController>();
    }

    void Start()
    {
        // Grant starting abilities and equip them.
        if (startingAbilities != null)
        {
            foreach (AbilityData ability in startingAbilities)
            {
                if (ability != null)
                    AcquireAbility(ability);
            }
        }
    }


    public bool AcquireAbility(AbilityData ability)
    {
        if (ability == null || ownedAbilities.Contains(ability))
            return false;

        ownedAbilities.Add(ability);
        OnInventoryChanged?.Invoke();
        Debug.Log($"[Inventory] Acquired: {ability.abilityName}");
        return true;
    }

    public void EquipAbility(int slot, AbilityData ability)
    {
        if (slot < 0 || slot > 3) return;
        if (ability != null && !ownedAbilities.Contains(ability))
        {
            Debug.LogWarning($"[Inventory] Cannot equip {ability.abilityName} — not owned.");
            return;
        }

        if (abilityController != null)
            abilityController.SetAbility(slot, ability);

        OnInventoryChanged?.Invoke();
    }

    /// <summary>Clears the ability in the given hotbar slot.</summary>
    public void UnequipSlot(int slot)
    {
        EquipAbility(slot, null);
    }

    public bool OwnsAbility(AbilityData ability) => ownedAbilities.Contains(ability);

    public void CheckStatUnlocks(PlayerStats stats)
    {
        if (abilityRegistry == null) return;

        foreach (AbilityData ability in abilityRegistry)
        {
            if (ability == null) continue;
            if (ownedAbilities.Contains(ability)) continue;
            if (string.IsNullOrEmpty(ability.requiredStatName) || ability.requiredStatLevel <= 0) continue;

            int currentStatValue = stats.GetStatValue(ability.requiredStatName);
            if (currentStatValue >= ability.requiredStatLevel)
            {
                AcquireAbility(ability);
                Debug.Log($"[Inventory] Stat unlock: {ability.abilityName} (required {ability.requiredStatName} {ability.requiredStatLevel})");
            }
        }
    }

    public PlayerInventoryData SaveInventory()
    {
        PlayerInventoryData data = new PlayerInventoryData();

        foreach (AbilityData ability in ownedAbilities)
            data.ownedAbilityNames.Add(ability.abilityName);

        if (abilityController != null)
        {
            AbilityData[] equipped = abilityController.GetAbilities();
            for (int i = 0; i < 4; i++)
            {
                data.equippedSlotNames[i] = (equipped != null && i < equipped.Length && equipped[i] != null)
                    ? equipped[i].abilityName
                    : null;
            }
        }

        return data;
    }

    public void LoadInventory(PlayerInventoryData data)
    {
        if (data == null || abilityRegistry == null) return;

        ownedAbilities.Clear();

        foreach (string name in data.ownedAbilityNames)
        {
            AbilityData found = FindInRegistry(name);
            if (found != null)
                ownedAbilities.Add(found);
        }

        for (int i = 0; i < 4; i++)
        {
            string slotName = (data.equippedSlotNames != null && i < data.equippedSlotNames.Length)
                ? data.equippedSlotNames[i]
                : null;

            AbilityData slotAbility = string.IsNullOrEmpty(slotName) ? null : FindInRegistry(slotName);
            if (abilityController != null)
                abilityController.SetAbility(i, slotAbility);
        }

        OnInventoryChanged?.Invoke();
    }

    private AbilityData FindInRegistry(string abilityName)
    {
        foreach (AbilityData a in abilityRegistry)
            if (a != null && a.abilityName == abilityName)
                return a;
        return null;
    }
}

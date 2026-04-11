using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PlayerInventoryData
{
    public List<string> ownedAbilityNames = new List<string>();
    public string[] equippedSlotNames = new string[4];
}

// Tracks which abilities the player owns and which are equipped in the four slots.
// Abilities can be unlocked by stat thresholds (CheckStatUnlocks) or by picking
// up ability cards dropped by enemies.
public class PlayerAbilityInventory : MonoBehaviour
{
    [Tooltip("Every ability that can appear in the game. Used for name-based save/load lookup.")]
    [SerializeField] private AbilityData[] abilityRegistry;

    [Tooltip("Abilities the player starts with pre-equipped (optional).")]
    [SerializeField] private AbilityData[] startingAbilities;

    private List<AbilityData> ownedAbilities = new List<AbilityData>();
    private AbilityController abilityController;

    public event Action OnInventoryChanged;

    public static event Action OnNewAbilityAcquired;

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
        OnNewAbilityAcquired?.Invoke();
        return true;
    }

    public void EquipAbility(int slot, AbilityData ability)
    {
        if (slot < 0 || slot > 3) return;
        if (ability != null && !ownedAbilities.Contains(ability))
        {
            return;
        }

        if (abilityController != null)
            abilityController.SetAbility(slot, ability);

        OnInventoryChanged?.Invoke();
    }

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

    public void ResetToDefaults()
    {
        ownedAbilities.Clear();
        if (abilityController != null)
            for (int i = 0; i < 4; i++)
                abilityController.SetAbility(i, null);
        if (startingAbilities != null)
            foreach (AbilityData ability in startingAbilities)
                if (ability != null) AcquireAbility(ability);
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

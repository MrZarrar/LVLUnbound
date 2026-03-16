using UnityEngine;

[CreateAssetMenu(fileName = "ChestData", menuName = "Loot/Chest Data")]
public class ChestData : ScriptableObject
{
    [Header("Loot Table")]
    public WeaponData[] possibleWeapons;
    public AbilityData[] possibleAbilities;

    [Header("Drop Settings")]
    [Tooltip("Total number of items to drop when opened")]
    public int numItemsToDrop = 2;

    [Tooltip("Probability each drop slot spawns a weapon (0 = abilities only, 1 = weapons only)")]
    [Range(0f, 1f)]
    public float weaponDropWeight = 0.4f;
}

using System.Collections.Generic;

// Root save container serialized to JSON and stored via SaveManager.
// Each sub-object maps 1:1 to a player component so loading can be split per-system.
[System.Serializable]
public class MasterSaveData
{
    public string lastScene = "Village";
    public PlayerStatData statData;
    public PlayerInventoryData inventoryData;
    public VitalsSaveData vitals;
    public WeaponSaveData weaponData;
    public ShadowArmySaveData shadowData;
}

[System.Serializable]
public class VitalsSaveData
{
    public float currentHealth;
    public float currentMana;
    public float currentStamina;
}

[System.Serializable]
public class WeaponSaveData
{
    public string equippedWeaponName;
    public List<string> ownedWeaponNames = new List<string>();
}

[System.Serializable]
public class ShadowArmySaveData
{
    public List<string> reserveShadowNames  = new List<string>();
    public List<int>    reserveShadowCounts = new List<int>();
}

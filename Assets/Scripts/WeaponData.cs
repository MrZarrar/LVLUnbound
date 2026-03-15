using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Weapons/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Info")]
    public string weaponName;
    [TextArea] public string description;
    public Sprite icon;

    [Header("Stats")]
    public float baseWeaponDamage = 10f;
    public float baseSwingSpeed = 1.0f; // 1.0 = 100% speed

    [Header("VFX")]
    public GameObject slashVFX;
    public float vfxDuration = 0.5f;

    [Header("Prefab")]
    public GameObject weaponPrefab; // Must have DamageDealer as a child component
}

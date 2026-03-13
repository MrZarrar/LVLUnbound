using UnityEngine;


public enum SpecialAbility { None, Poison, TeleportOnHit, FlashStep, DashStep }

[CreateAssetMenu(fileName = "EnemyData", menuName = "Enemy Data")]
public class EnemyData : ScriptableObject
{
    public GameObject enemyPrefab;

    public string deathAnimationName;

    [Header("Effects")]
    public GameObject spawnVFX;

    [Header("Enemy Stats")]
    public float health = 3;
    public int XPDrop = 10;

    [Header("Movement")]
    public float agentSpeed = 3.5f; // Chase speed
    public float patrolSpeed = 1.5f;
    public float aggroRange = 20f; // Standard aggro range
    public float stoppingDistance = 2f;


    [Header("Melee Attack")]
    public bool hasMeleeAttack = true;
    public float meleeAttackRange = 1.5f;
    public float meleeAttackCD = 2f;
    public float meleeWeaponDamage = 10f;

    [Header("Ranged Attack")]
    public bool hasRangedAttack = false;
    public GameObject projectilePrefab;
    public float rangedAttackRange = 15f; // Max range for ranged attack
    public float rangedAttackCD = 5f;
    public float rangedWeaponDamage = 10f; 
    public float projectileRadius = 0.5f;
    public float projectileSpeed = 10f;

    
    [Header("AI & Abilities")]
    public float fleeDistance = 10f;
    
    [Tooltip("The special ability this enemy uses.")]
    public SpecialAbility specialAbility = SpecialAbility.None;

    [Tooltip("General cooldown for the special ability (Dash, Flash, etc.)")]
    public float specialAbilityCooldown = 8f;
    
    [Tooltip("The 'sweet spot' distance to be in to use a special move (like a Dash)")]
    public float specialAbilityRange = 10f;
    
    [Tooltip("For Mages: Teleport only when health is below this")]
    public float healthThreshold = 0.25f;

    [Tooltip("For Vampires: How close to the player to flash step")]
    public float flashStepRadius = 3f;


    
    [Header("Ability Loot Drop")]
    [Tooltip("Ability ScriptableObject to drop when this enemy dies. Leave empty for no drop.")]
    public AbilityData abilityDrop;
    [Range(0f, 1f)]
    [Tooltip("0 = never drops, 1 = always drops.")]
    public float dropChance = 0.35f;

    [Header("Poison (for Zombie)")]
    public float poisonDuration = 3f;
    public float poisonSlowAmount = 0.5f;

    [Header("Teleport (for Vampire)")]
    public float teleportCooldown = 5f;
    public GameObject teleportOutVFX;
    public GameObject teleportInVFX;

    [Header("Shadow")]
    [Tooltip("Portrait icon shown on shadow army cards. Assign a sprite in the Inspector.")]
    public Sprite icon;

    [Header("Shadow Extraction")]
    [Tooltip("Whether this enemy's soul can be extracted at all.")]
    public bool canBeShadowExtracted = true;
    [Range(0f, 1f)]
    [Tooltip("Per-attempt chance of successful extraction. Lower = harder to extract (use ~0.1 for bosses, ~0.8 for weak enemies).")]
    public float shadowExtractionChance = 0.7f;
    [Tooltip("Mana drained per second while this shadow is actively summoned.")]
    public float shadowManaPerSecond = 2f;
}
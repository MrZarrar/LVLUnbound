using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;


[System.Serializable]
public class Stat
{
    public string name; 
    public int baseValue; 
    public int GetValue() { return baseValue; }
}


[System.Serializable]
public class PlayerStatData
{
    public int level;
    public int currentXP;
    public int xpToNextLevel;
    public int strength;
    public int agility;
    public int intelligence;
    public int vitality;
    public int unspentPoints;
}

public class PlayerStats : MonoBehaviour


{

    [Header("Movement Stats")]
    [SerializeField] private float baseSprintSpeed = 6.0f;
    [SerializeField] private float baseStaminaRegen = 2f;
    [SerializeField] private float baseStaminaDrain = 90f;
    [Space]
    [SerializeField] private float agiSprintBonus = 0.02f;     // Bonus speed per agility point
    [SerializeField] private float agiFlightBonus = 0.02f;     // Bonus flight speed per agility point
    [SerializeField] private float agiRegenBonus = 0.01f;      // Bonus regen per agility point
    [SerializeField] private float agiDrainReduction = 0.005f;  // Drain reduction per agility point
    [SerializeField] private float minStaminaDrain = 2f;

    [Header("Ranged Combat")]
    [SerializeField] private GameObject manaBlastPrefab;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private float manaCost = 10f;

    [SerializeField] private float baseProjectileSpeed = 20f;
    [SerializeField] private float agiProjectileSpeedBonus = 0.2f;

    [SerializeField] private RectTransform reticleRectTransform;

    [SerializeField] private LayerMask aimLayerMask;


    [Header("Audio")]
    [SerializeField] private AudioClip levelUpClip;

    [Header("Core Components")]
    [SerializeField] private HealthSystem healthSystem;
    [SerializeField] GameObject levelUpVFX;

    private DamageDealer playerWeapon;
    private Animator animator;
    private Character character;

    [Header("Leveling")]
    [SerializeField] private XPBar xpBar;
    public int level = 1;
    public int currentXP = 0;
    public int xpToNextLevel = 100;

    [Header("Primary Stats")]
    public Stat strength;
    public Stat agility;
    public Stat intelligence;
    public Stat vitality;

    [Header("Stats UI")]
    [SerializeField] private TextMeshProUGUI unspentPointsText;
    [SerializeField] private TextMeshProUGUI strText;
    [SerializeField] private TextMeshProUGUI agiText;
    [SerializeField] private TextMeshProUGUI intText;
    [SerializeField] private TextMeshProUGUI vitText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI statsKeybindText;

    public int unspentPoints = 0;
    private int enemyLayer;
    private Collider[] allPlayerColliders;  

    public PlayerStatData GetStatData()
    {
        return new PlayerStatData
        {
            level         = this.level,
            currentXP     = this.currentXP,
            xpToNextLevel = this.xpToNextLevel,
            strength      = this.strength.baseValue,
            agility       = this.agility.baseValue,
            intelligence  = this.intelligence.baseValue,
            vitality      = this.vitality.baseValue,
            unspentPoints = this.unspentPoints
        };
    }

    public void SaveStats(GameManager gm)
    {
        gm.StoreSavedStats(GetStatData());
        Debug.Log("PLAYER STATS SAVED.");
    }

    public void LoadStats(PlayerStatData data)
    {
        this.level         = data.level;
        this.currentXP     = data.currentXP;
        this.xpToNextLevel = data.xpToNextLevel;
        this.strength.baseValue     = data.strength;
        this.agility.baseValue      = data.agility;
        this.intelligence.baseValue = data.intelligence;
        this.vitality.baseValue     = data.vitality;
        this.unspentPoints          = data.unspentPoints;

        EnforceMinimumStats();
        UpdateAllStats(refillVitals: true);

        if (xpBar != null)
            xpBar.SetLevel(this.level, this.currentXP, this.xpToNextLevel);

        Debug.Log("PLAYER STATS LOADED.");
    }

    private void EnforceMinimumStats()
    {
        const int MIN_STAT = 10;
        if (strength.baseValue    < MIN_STAT) strength.baseValue    = MIN_STAT;
        if (agility.baseValue     < MIN_STAT) agility.baseValue     = MIN_STAT;
        if (intelligence.baseValue < MIN_STAT) intelligence.baseValue = MIN_STAT;
        if (vitality.baseValue    < MIN_STAT) vitality.baseValue    = MIN_STAT;
        if (level < 1)           level         = 1;
        if (xpToNextLevel < 10) xpToNextLevel = 10;
    }

    void Awake()
    {
        if (healthSystem == null) healthSystem = GetComponent<HealthSystem>();

        animator = GetComponent<Animator>();
        character = GetComponent<Character>();

        allPlayerColliders = GetComponentsInChildren<Collider>();

        EnforceMinimumStats();
        UpdateAllStats(refillVitals: true); // Start with full vitals

        if (xpBar != null)
        {
            xpBar.SetLevel(level, currentXP, xpToNextLevel);
        }

        enemyLayer = LayerMask.NameToLayer("Enemy");
    }

    public void AddXP(int xpAmount)
    {
        currentXP += xpAmount;
        if (xpBar != null) xpBar.SetXP(currentXP);

        if (currentXP >= xpToNextLevel)
        {
            LevelUp();
        }
    }

    private void LevelUp()
    {
        level++;
        if (levelUpClip != null) AudioSource.PlayClipAtPoint(levelUpClip, transform.position);
        if (levelUpVFX != null)
        {
            GameObject UpVFX = Instantiate(levelUpVFX, transform.position, Quaternion.identity);
        }
        currentXP -= xpToNextLevel;
        xpToNextLevel = (int)(xpToNextLevel * 1.2f);

        unspentPoints += 1;


        UpdateAllStats(refillVitals: true); // Refill health and mana on level up
        UpdateStatUI();
        CheckAbilityUnlocks();

        if (xpBar != null)
        {
            xpBar.SetLevel(level, currentXP, xpToNextLevel);
        }
    }

    public void UpdateStatUI()
    {
        if (unspentPointsText == null) return;

        unspentPointsText.text = $"{unspentPoints}";
        strText.text = $"{strength.GetValue()}";
        agiText.text = $"{agility.GetValue()}";
        intText.text = $"{intelligence.GetValue()}";
        vitText.text = $"{vitality.GetValue()}";
        levelText.text = $"{level}";

        // Update StatsKeybind color based on unspent points
        if (statsKeybindText != null)
        {
            statsKeybindText.color = unspentPoints > 0 ? Color.green : Color.white;
        }
    }

    public void IncreaseStrength() { IncreaseStat(strength); CheckAbilityUnlocks(); }
    public void IncreaseAgility() { IncreaseStat(agility); CheckAbilityUnlocks(); }
    public void IncreaseIntelligence() { IncreaseStat(intelligence); CheckAbilityUnlocks(); }
    public void IncreaseVitality() { IncreaseStat(vitality); CheckAbilityUnlocks(); }

    public int GetStatValue(string statName)
    {
        switch (statName.ToLower())
        {
            case "strength":    return strength.GetValue();
            case "agility":     return agility.GetValue();
            case "intelligence":return intelligence.GetValue();
            case "vitality":    return vitality.GetValue();
            default: return 0;
        }
    }

    private void CheckAbilityUnlocks()
    {
        PlayerAbilityInventory inv = GetComponent<PlayerAbilityInventory>();
        if (inv != null) inv.CheckStatUnlocks(this);
    }

    private void IncreaseStat(Stat statToIncrease)
    {
        Debug.Log($"[STATS DEBUG] Attempting to increase {statToIncrease.name}. Points available: {unspentPoints}");

        if (unspentPoints > 0)
        {
            Debug.Log($"[STATS] Increasing {statToIncrease.name}. New Value: {statToIncrease.GetValue() + 1}");
            unspentPoints--;
            statToIncrease.baseValue++;
            UpdateAllStats(refillVitals: false); // Don't refill health/mana when increasing stats
            UpdateStatUI();   
        }
        else
        {
            Debug.LogWarning("[STATS DEBUG] Cannot spend point: Unspent points is 0.");
        }
    }

    private void UpdateAllStats(bool refillVitals = false)
    {
        UpdateVitals(refillVitals);
        UpdateWeaponStats();
        UpdateMovementStats();
    }

    private void UpdateMovementStats()
    {
        if (character == null) return;

        int agi = agility.GetValue();

        float totalSprintSpeed = baseSprintSpeed + (agi * agiSprintBonus);
        float totalStaminaRegen = baseStaminaRegen + (agi * agiRegenBonus);

        float totalStaminaDrain = baseStaminaDrain - (agi * agiDrainReduction);

        totalStaminaDrain = Mathf.Max(totalStaminaDrain, minStaminaDrain);

        character.SetMovementStats(totalSprintSpeed, totalStaminaRegen, totalStaminaDrain);

        if (character.flyBaseFlightSpeed > 0f)
        {
            character.flyFlightSpeed = character.flyBaseFlightSpeed + (agi * agiFlightBonus);
            character.flyBoostSpeed  = character.flyBaseBoostSpeed  + (agi * agiFlightBonus);
        }
    }


    private void UpdateVitals(bool refillVitals = false)
    {
        float newMaxHealth = vitality.GetValue() * 15;
        float newMaxMana = intelligence.GetValue() * 10;
        float newMaxStamina = agility.GetValue() * 10;

        if (healthSystem != null)
        {
            healthSystem.InitializeVitals(newMaxHealth, newMaxMana, newMaxStamina, refillVitals);
        }
    }

    private void UpdateWeaponStats()
    {
        // Check if a weapon is actually equipped
        if (playerWeapon == null)
        {
            if (animator != null) animator.SetFloat("AttackSpeed", 1f);
            return;
        }

        // Update Weapon Damage
        float strengthBonus = 1.0f + (strength.GetValue() * 0.1f);
        playerWeapon.UpdateDamage(strengthBonus);

        // Update Swing Speed
        if (animator != null)
        {
            float agilityBonus = agility.GetValue() * 0.005f;
            float totalSwingSpeed = playerWeapon.GetBaseSwingSpeed() + agilityBonus;
            animator.SetFloat("AttackSpeed", totalSwingSpeed);
        }
    }

    public void SetActiveWeapon(DamageDealer newWeapon)
    {
        playerWeapon = newWeapon;
        UpdateWeaponStats();
    }

    public void CastManaBlast()
    {
        if (manaBlastPrefab == null)
        {
            Debug.LogError("Mana Blast Prefab is not set in PlayerStats!");
            return;
        }

        if (!healthSystem.TryUseMana(manaCost))
        {
            Debug.Log("Not enough mana to cast!");
            return;
        }

        Vector3 targetPoint;

        Ray ray = Camera.main.ScreenPointToRay(reticleRectTransform.position);


        if (Physics.Raycast(ray, out RaycastHit hit, 100f, aimLayerMask))
        {
            targetPoint = hit.point;
        }
        else
        {
            targetPoint = ray.GetPoint(100f);
        }

        Vector3 direction = (targetPoint - projectileSpawnPoint.position).normalized;
        Quaternion lookRotation = Quaternion.LookRotation(direction);

        GameObject blast = Instantiate(
            manaBlastPrefab,
            projectileSpawnPoint.position,
            lookRotation
        );

        float baseSpellDamage = 5f;
        float intelligenceMultiplier = 1.0f + (intelligence.GetValue() * 0.1f);

        float totalProjectileSpeed = baseProjectileSpeed + (agility.GetValue() * agiProjectileSpeedBonus);

        float damage = baseSpellDamage * intelligenceMultiplier;

        Projectiles projectileScript = blast.GetComponent<Projectiles>();
        if (projectileScript != null)
        {

            projectileScript.Setup(damage, enemyLayer, allPlayerColliders, totalProjectileSpeed);
        }
    }
}


using UnityEngine;

public enum EnemyRole
{
    MeleeRusher,
    MeleeTank,
    RangedKiter,
    Hybrid,
    Fodder
}

[System.Serializable]
public struct EnemyScaling
{
    [Tooltip("Multiplier for health (1.0 = no change)")]
    public float healthMultiplier;
    [Tooltip("Multiplier for all damage (melee + ranged)")]
    public float damageMultiplier;
    [Tooltip("Multiplier for movement speed (chase + patrol)")]
    public float speedMultiplier;
    [Tooltip("Multiplier for XP reward")]
    public float xpMultiplier;

    public static EnemyScaling Default => new EnemyScaling
    {
        healthMultiplier = 1f,
        damageMultiplier = 1f,
        speedMultiplier = 1f,
        xpMultiplier = 1f
    };
}

[System.Serializable]
public class AdaptiveEnemyEntry
{
    public EnemyData enemyData;
    public EnemyRole role;
    [Range(1, 3)] public int difficultyTier = 1;
}

[System.Serializable]
public class AdaptiveWaveTier
{
    public int spawnCount = 6;
    public float timeBetweenSpawns = 3f;
    [Range(1, 3)] public int maxDifficultyTier = 1;

    [Header("Enemy Stat Scaling")]
    public EnemyScaling scaling = EnemyScaling.Default;
}

// ScriptableObject that defines how adaptive waves are built.
// counterPlayRatio controls how strongly enemies counter the player's build;
// satisfactionRatio controls the proportion of easy fodder enemies added for pacing.
[CreateAssetMenu(fileName = "AdaptiveWaveConfig", menuName = "Adaptive Wave Config")]
public class AdaptiveWaveConfig : ScriptableObject
{
    [Header("Enemy Pool")]
    public AdaptiveEnemyEntry[] enemyPool;

    [Header("Wave Tiers")]
    public AdaptiveWaveTier[] waveTiers;

    [Header("Composition Tuning")]
    [Range(0.3f, 0.8f)] public float counterPlayRatio = 0.6f;
    [Range(0.1f, 0.4f)] public float satisfactionRatio = 0.25f;
}

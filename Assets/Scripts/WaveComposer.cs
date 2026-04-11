using System.Collections.Generic;
using UnityEngine;

// Builds adaptive enemy lists based on the player's current build profile.
// Enemies are weighted toward roles that counter the player's dominant stat,
// with a small "satisfaction" bias toward weaker fodder enemies for pacing.
public static class WaveComposer
{
    private static readonly List<AdaptiveEnemyEntry> _availableBuffer = new List<AdaptiveEnemyEntry>(32);
    private static readonly List<AdaptiveEnemyEntry> _candidatesBuffer = new List<AdaptiveEnemyEntry>(32);

    public static List<EnemyData> ComposeWave(
        BuildProfile profile,
        AdaptiveWaveConfig config,
        int waveIndex)
    {
        AdaptiveWaveTier tier = config.waveTiers[waveIndex];

        Dictionary<EnemyRole, float> roleWeights = CalculateRoleWeights(
            profile, config.counterPlayRatio, config.satisfactionRatio);

        _availableBuffer.Clear();
        for (int i = 0; i < config.enemyPool.Length; i++)
        {
            if (config.enemyPool[i].difficultyTier <= tier.maxDifficultyTier)
                _availableBuffer.Add(config.enemyPool[i]);
        }

        List<EnemyData> result = new List<EnemyData>();

        for (int i = 0; i < tier.spawnCount; i++)
        {
            EnemyRole selectedRole = WeightedRandomRole(roleWeights);

            _candidatesBuffer.Clear();
            for (int j = 0; j < _availableBuffer.Count; j++)
            {
                if (_availableBuffer[j].role == selectedRole)
                    _candidatesBuffer.Add(_availableBuffer[j]);
            }

            List<AdaptiveEnemyEntry> candidates = _candidatesBuffer.Count > 0
                ? _candidatesBuffer
                : _availableBuffer;

            EnemyData picked = SelectByStatFitness(candidates, selectedRole, profile);
            result.Add(picked);
        }

        return result;
    }

    private static EnemyData SelectByStatFitness(
        List<AdaptiveEnemyEntry> candidates, EnemyRole role, BuildProfile profile)
    {
        if (candidates.Count == 1) return candidates[0].enemyData;

        // Score each candidate by how well its stats fit the role's purpose.
        // Higher score = more likely to be picked. Uses weighted random
        // not deterministic, rather  biased toward better fits.
        float[] scores = new float[candidates.Count];

        for (int i = 0; i < candidates.Count; i++)
        {
            scores[i] = ScoreEnemy(candidates[i].enemyData, role, profile);
        }

        return WeightedRandomPick(candidates, scores);
    }

    private static float ScoreEnemy(EnemyData data, EnemyRole role, BuildProfile profile)
    {
        // Base score of 1 so every enemy has a chance.
        float score = 1f;

        switch (role)
        {
            case EnemyRole.MeleeRusher:
                // Rushers should be fast with decent melee damage.
                score += data.agentSpeed * 0.3f;
                score += data.meleeWeaponDamage * 0.1f;
                break;

            case EnemyRole.MeleeTank:
                // Tanks need high health to absorb burst damage.
                score += data.health * 0.15f;
                score += data.meleeWeaponDamage * 0.05f;
                break;

            case EnemyRole.RangedKiter:
                // Kiters benefit from long range and high ranged damage.
                score += data.rangedWeaponDamage * 0.1f;
                score += data.rangedAttackRange * 0.1f;
                break;

            case EnemyRole.Hybrid:
                // Hybrids score on versatility — both attack types contribute.
                if (data.hasMeleeAttack) score += data.meleeWeaponDamage * 0.08f;
                if (data.hasRangedAttack) score += data.rangedWeaponDamage * 0.08f;
                score += data.health * 0.05f;
                break;

            case EnemyRole.Fodder:
                // Lower stats = better fodder (satisfying to kill).
                // Invert so weak enemies score higher.
                score += 10f / Mathf.Max(data.health, 1f);
                break;
        }

        return Mathf.Max(score, 0.1f);
    }

    private static EnemyData WeightedRandomPick(
        List<AdaptiveEnemyEntry> candidates, float[] scores)
    {
        float total = 0f;
        for (int i = 0; i < scores.Length; i++) total += scores[i];

        float roll = Random.value * total;
        float cumulative = 0f;

        for (int i = 0; i < candidates.Count; i++)
        {
            cumulative += scores[i];
            if (roll <= cumulative) return candidates[i].enemyData;
        }

        return candidates[candidates.Count - 1].enemyData;
    }

    private static Dictionary<EnemyRole, float> CalculateRoleWeights(
        BuildProfile profile, float counterRatio, float satRatio)
    {
        var weights = new Dictionary<EnemyRole, float>
        {
            { EnemyRole.MeleeRusher, 0.2f },
            { EnemyRole.MeleeTank, 0.2f },
            { EnemyRole.RangedKiter, 0.2f },
            { EnemyRole.Hybrid, 0.2f },
            { EnemyRole.Fodder, 0.2f }
        };

        if (profile.IsBalanced) return weights;

        if (profile.IsMeleeFocused)
        {
            weights[EnemyRole.RangedKiter] += counterRatio * profile.StrengthWeight;
            weights[EnemyRole.Hybrid] += counterRatio * 0.3f * profile.StrengthWeight;
            weights[EnemyRole.Fodder] += satRatio * profile.StrengthWeight;
        }

        if (profile.IsCasterFocused)
        {
            weights[EnemyRole.MeleeRusher] += counterRatio * profile.IntelligenceWeight;
            weights[EnemyRole.Fodder] += satRatio * profile.IntelligenceWeight;
        }

        if (profile.IsAgilityFocused)
        {
            weights[EnemyRole.MeleeTank] += counterRatio * profile.AgilityWeight;
            weights[EnemyRole.Fodder] += satRatio * profile.AgilityWeight;
        }

        if (profile.IsTankFocused)
        {
            weights[EnemyRole.RangedKiter] += counterRatio * 0.5f * profile.VitalityWeight;
            weights[EnemyRole.Hybrid] += counterRatio * 0.5f * profile.VitalityWeight;
            weights[EnemyRole.Fodder] += satRatio * profile.VitalityWeight;
        }

        float total = 0f;
        foreach (var kvp in weights) total += kvp.Value;

        var keys = new EnemyRole[] {
            EnemyRole.MeleeRusher, EnemyRole.MeleeTank,
            EnemyRole.RangedKiter, EnemyRole.Hybrid, EnemyRole.Fodder
        };
        foreach (var key in keys)
            weights[key] /= total;

        return weights;
    }

    private static EnemyRole WeightedRandomRole(Dictionary<EnemyRole, float> weights)
    {
        float roll = Random.value;
        float cumulative = 0f;

        EnemyRole last = EnemyRole.Fodder;
        foreach (var kvp in weights)
        {
            cumulative += kvp.Value;
            last = kvp.Key;
            if (roll <= cumulative) return kvp.Key;
        }

        return last;
    }
}

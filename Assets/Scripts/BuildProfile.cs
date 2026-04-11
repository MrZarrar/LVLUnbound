using UnityEngine;

// Snapshot of the player's stat distribution, computed once per wave.
// Only invested points (above the base value of 10) count toward a build weight,
// so a brand new player is always treated as balanced.
public class BuildProfile
{
    public float StrengthWeight { get; private set; }
    public float AgilityWeight { get; private set; }
    public float IntelligenceWeight { get; private set; }
    public float VitalityWeight { get; private set; }

    public bool IsMeleeFocused { get; private set; }
    public bool IsCasterFocused { get; private set; }
    public bool IsAgilityFocused { get; private set; }
    public bool IsTankFocused { get; private set; }
    public bool IsBalanced { get; private set; }

    private const int BASE_STAT = 10;
    // A stat is "dominant" when it accounts for 35%+ of all invested points.
    private const float DOMINANCE_THRESHOLD = 0.35f;

    public BuildProfile(int strength, int agility, int intelligence, int vitality)
    {
        int investedStr = Mathf.Max(0, strength - BASE_STAT);
        int investedAgi = Mathf.Max(0, agility - BASE_STAT);
        int investedInt = Mathf.Max(0, intelligence - BASE_STAT);
        int investedVit = Mathf.Max(0, vitality - BASE_STAT);
        int total = investedStr + investedAgi + investedInt + investedVit;

        if (total == 0)
        {
            StrengthWeight = 0.25f;
            AgilityWeight = 0.25f;
            IntelligenceWeight = 0.25f;
            VitalityWeight = 0.25f;
        }
        else
        {
            StrengthWeight = (float)investedStr / total;
            AgilityWeight = (float)investedAgi / total;
            IntelligenceWeight = (float)investedInt / total;
            VitalityWeight = (float)investedVit / total;
        }

        IsMeleeFocused = StrengthWeight >= DOMINANCE_THRESHOLD;
        IsCasterFocused = IntelligenceWeight >= DOMINANCE_THRESHOLD;
        IsAgilityFocused = AgilityWeight >= DOMINANCE_THRESHOLD;
        IsTankFocused = VitalityWeight >= DOMINANCE_THRESHOLD;
        IsBalanced = !IsMeleeFocused && !IsCasterFocused && !IsAgilityFocused && !IsTankFocused;
    }

    public static BuildProfile FromPlayer(PlayerStats stats)
    {
        return new BuildProfile(
            stats.strength.GetValue(),
            stats.agility.GetValue(),
            stats.intelligence.GetValue(),
            stats.vitality.GetValue()
        );
    }
}

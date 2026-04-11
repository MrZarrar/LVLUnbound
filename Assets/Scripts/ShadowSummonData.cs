using UnityEngine;

// Ability that opens the Shadow Army panel when used.
// Also acts as a marker type - ShadowRagdoll checks for this in the player's
// ability slots to decide whether to show the extraction prompt.
[CreateAssetMenu(fileName = "ShadowSummonData", menuName = "Abilities/Shadow Summon")]
public class ShadowSummonData : AbilityData
{
    public override void Execute(GameObject caster, GameObject target)
    {
        if (GameManager.instance != null)
            GameManager.instance.ToggleShadowArmyMenu();
    }
}

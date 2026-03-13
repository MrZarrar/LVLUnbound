using UnityEngine;

[CreateAssetMenu(fileName = "ShadowSummonData", menuName = "Abilities/Shadow Summon")]
public class ShadowSummonData : AbilityData
{
    public override void Execute(GameObject caster, GameObject target)
    {
        if (GameManager.instance != null)
            GameManager.instance.ToggleShadowArmyMenu();
    }
}

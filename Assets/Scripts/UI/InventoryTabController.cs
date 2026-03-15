using UnityEngine;

public class InventoryTabController : MonoBehaviour
{
    [SerializeField] private GameObject abilitiesContent;
    [SerializeField] private GameObject weaponsContent;

    public void ShowAbilities()
    {
        if (abilitiesContent != null) abilitiesContent.SetActive(true);
        if (weaponsContent != null)  weaponsContent.SetActive(false);
    }

    public void ShowWeapons()
    {
        if (abilitiesContent != null) abilitiesContent.SetActive(false);
        if (weaponsContent != null)  weaponsContent.SetActive(true);
    }

    void OnEnable()
    {
        ShowAbilities(); // Default to Abilities tab when panel opens
    }
}

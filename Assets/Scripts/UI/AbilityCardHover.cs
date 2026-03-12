using UnityEngine.EventSystems;
using UnityEngine;


/// <summary>
/// Attach to any ability card UI element.
/// Shows the AbilityTooltipUI on pointer enter and hides it on pointer exit.
/// Added automatically by AbilityInventoryUI.Rebuild() — no manual setup needed per card.
/// </summary>
public class AbilityCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private AbilityData _ability;

    public void Setup(AbilityData ability)
    {
        _ability = ability;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_ability != null && AbilityTooltipUI.Instance != null)
            AbilityTooltipUI.Instance.Show(_ability);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (AbilityTooltipUI.Instance != null)
            AbilityTooltipUI.Instance.Hide();
    }
}

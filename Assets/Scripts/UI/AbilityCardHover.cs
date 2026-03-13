using UnityEngine.EventSystems;
using UnityEngine;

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

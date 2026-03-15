using UnityEngine.EventSystems;
using UnityEngine;

public class WeaponCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private WeaponData _weapon;

    public void Setup(WeaponData weapon)
    {
        _weapon = weapon;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_weapon != null && WeaponTooltipUI.Instance != null)
            WeaponTooltipUI.Instance.Show(_weapon);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (WeaponTooltipUI.Instance != null)
            WeaponTooltipUI.Instance.Hide();
    }
}

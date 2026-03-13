using UnityEngine.EventSystems;
using UnityEngine;

public class ShadowCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private EnemyData _data;

    public void Setup(EnemyData data)
    {
        _data = data;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_data != null && ShadowTooltipUI.Instance != null)
            ShadowTooltipUI.Instance.Show(_data);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (ShadowTooltipUI.Instance != null)
            ShadowTooltipUI.Instance.Hide();
    }
}

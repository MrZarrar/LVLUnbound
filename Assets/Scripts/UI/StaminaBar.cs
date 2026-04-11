using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public class StaminaBar : MonoBehaviour
{
    public Slider slider;
    public Gradient gradient;
    public Image fill;

    private float _lastStamina = -1f;

    public void SetMaxStamina(float stamina)
    {
        slider.maxValue = stamina;
        slider.value = stamina;
        fill.color = gradient.Evaluate(1f);
        _lastStamina = stamina;
    }

    public void SetStamina(float stamina)
    {
        if (Mathf.Approximately(stamina, _lastStamina)) return;
        _lastStamina = stamina;

        slider.value = stamina;
        fill.color = gradient.Evaluate(slider.normalizedValue);
    }
}

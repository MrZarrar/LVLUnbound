using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public class ManaBar : MonoBehaviour
{
    public Slider slider;
    public Gradient gradient;
    public Image fill;

    private int _lastMana = -1;

    public void SetMaxMana(int mana)
    {
        slider.maxValue = mana;
        slider.value = mana;
        fill.color = gradient.Evaluate(1f);
        _lastMana = mana;
    }

    public void SetMana(int mana)
    {
        if (mana == _lastMana) return;
        _lastMana = mana;

        slider.value = mana;
        fill.color = gradient.Evaluate(slider.normalizedValue);
    }
}

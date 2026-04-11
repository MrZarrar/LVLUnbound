using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Slider-based health bar with a colour gradient (green -> red).
// Uses a _lastHP guard to skip redundant slider and text updates on unchanged values.
public class HealthBar : MonoBehaviour
{
    public Slider slider;
    public Gradient gradient;
    public Image fill;

    [Header("Text Display")]
    [SerializeField] private TextMeshProUGUI hpText;
    private int currentMaxHealth;
    private int _lastHP = -1;



    public void SetMaxHP(int hp)
    {
        slider.maxValue = hp;
        slider.value = hp;

        fill.color = gradient.Evaluate(1f);

        currentMaxHealth = hp;
        _lastHP = hp;
        if (hpText != null)
        {
            hpText.text = $"{hp} / {hp}";
        }

    }
    public void SetHP(int hp)
    {
        if (hp == _lastHP) return;
        _lastHP = hp;

        slider.value = hp;

        fill.color = gradient.Evaluate(slider.normalizedValue);

        if (hpText != null)
        {
            hpText.text = $"{hp} / {currentMaxHealth}";
        }

    }
}

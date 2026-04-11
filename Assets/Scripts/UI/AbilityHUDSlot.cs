using UnityEngine;
using UnityEngine.UI;
using TMPro;

// HUD widget for a single ability hotbar slot.
// The cooldown overlay uses a radial fill: fillAmount of 1 = on cooldown, 0 = ready.
public class AbilityHUDSlot : MonoBehaviour
{
    [Tooltip("Which hotbar slot this widget represents (0 = key 1, 3 = key 4).")]
    [SerializeField] private int slotIndex;

    [SerializeField] private AbilityController abilityController;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image cooldownOverlay;   // Filled Image; 0 = ready, 1 = on cooldown
    [SerializeField] private GameObject emptyIndicator;

    void Start()
    {
        // Auto-find on the player if not assigned.
        if (abilityController == null)
            abilityController = FindFirstObjectByType<AbilityController>();
    }

    void Update()
    {
        if (abilityController == null) return;

        AbilityData ability = abilityController.GetAbility(slotIndex);
        bool hasAbility = ability != null;

        if (iconImage != null)
        {
            iconImage.gameObject.SetActive(hasAbility);
            if (hasAbility && ability.icon != null)
                iconImage.sprite = ability.icon;
        }

        if (emptyIndicator != null)
            emptyIndicator.SetActive(!hasAbility);

        if (cooldownOverlay != null)
        {
            // fillAmount = 1 when cooldown is active, 0 when ready.
            float normalized = hasAbility ? 1f - abilityController.GetCooldownNormalized(slotIndex) : 0f;
            cooldownOverlay.fillAmount = normalized;
            cooldownOverlay.gameObject.SetActive(hasAbility && normalized > 0f);
        }
    }
}

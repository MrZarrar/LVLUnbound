using UnityEngine;
using UnityEngine.UI;
using TMPro;


/// <summary>
/// HUD widget for one of the four active ability slots (keys 1–4).
///
/// HOW TO SET UP IN UNITY:
///   1. In your HUD Canvas create a row of 4 panels.
///   2. Each panel needs:
///        - A background Image
///        - An "Icon" child Image   (assign to iconImage)
///        - A "Cooldown" child Image with Image Type = Filled, Fill Method = Radial 360
///          (assign to cooldownOverlay; fillAmount 0 = ready, 1 = full cooldown)
///        - A "KeyLabel" child TextMeshProUGUI showing "1", "2", "3", "4"
///        - An "EmptyIcon" child GameObject shown when no ability is equipped
///   3. Add this component and assign slotIndex (0–3) + the AbilityController reference.
/// </summary>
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

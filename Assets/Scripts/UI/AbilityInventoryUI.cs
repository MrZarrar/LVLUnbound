using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


/// <summary>
/// Inventory panel opened with Tab.  Shows:
///   - Row of 4 active slot buttons at the top (keys 1–4).
///   - Scrollable grid of all owned abilities below.
///
/// HOW TO SET UP IN UNITY:
///   1. Create a Canvas (Screen Space – Overlay) and add a Panel child.
///   2. Disable the Panel by default (Toggle() enables/disables it).
///   3. Inside the panel:
///        a. "SlotsRow" — 4 Button children, each with an Image + TextMeshProUGUI.
///           Assign the 4 buttons to activeSlotButtons[0..3].
///        b. "OwnedGrid" — a ScrollRect/GridLayoutGroup parent.
///           Assign its content RectTransform to ownedAbilitiesContainer.
///   4. Create a simple "AbilityCard" prefab: Panel with Icon Image + Name TMP.
///      Assign it to abilityCardPrefab.
///   5. Attach this component to the panel root and assign PlayerAbilityInventory + AbilityController.
/// </summary>
public class AbilityInventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerAbilityInventory inventory;
    [SerializeField] private AbilityController abilityController;

    [Header("Active Slots Row (top of panel)")]
    [Tooltip("4 slot buttons in order (slot 0 = key 1 ... slot 3 = key 4).")]
    [SerializeField] private Button[] activeSlotButtons = new Button[4];

    [Header("Owned Abilities Grid")]
    [SerializeField] private RectTransform ownedAbilitiesContainer;
    [SerializeField] private GameObject abilityCardPrefab;
    [Tooltip("Shrinks each card's pointer-event hit area (negative = inset from edge). Tune in Play Mode to match your visible icon size.")]
    [SerializeField] private Vector4 cardRaycastPadding = new Vector4(-12, -12, -12, -12);

    // The ability the player has clicked in the owned grid, awaiting slot assignment.
    private AbilityData selectedAbility;
    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    void Awake()
    {
        if (inventory == null)
            inventory = FindFirstObjectByType<PlayerAbilityInventory>();
        if (abilityController == null)
            abilityController = FindFirstObjectByType<AbilityController>();
    }

    void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += Rebuild;

        Rebuild();
        UpdateSlotButtons();
    }

    void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= Rebuild;

        selectedAbility = null;
        AbilityTooltipUI.Instance?.Hide();
    }

    // -------------------------------------------------------------------------
    // PUBLIC
    // -------------------------------------------------------------------------

    public void Toggle()
    {
        gameObject.SetActive(!gameObject.activeSelf);
    }

    // -------------------------------------------------------------------------
    // SLOT BUTTONS (top row)
    // -------------------------------------------------------------------------

    void UpdateSlotButtons()
    {
        if (abilityController == null) return;

        for (int i = 0; i < activeSlotButtons.Length; i++)
        {
            if (activeSlotButtons[i] == null) continue;

            AbilityData equipped = abilityController.GetAbility(i);
            int capturedIndex = i;

            // Update button label.
            TextMeshProUGUI label = activeSlotButtons[i].GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
                label.text = equipped != null ? equipped.abilityName : $"[{i + 1}] Empty";

            // Update button icon.
            Image img = activeSlotButtons[i].GetComponent<Image>();
            if (img != null && equipped != null && equipped.icon != null)
                img.sprite = equipped.icon;

            // Wire click: equip the selected ability to this slot.
            activeSlotButtons[i].onClick.RemoveAllListeners();
            activeSlotButtons[i].onClick.AddListener(() =>
            {
                if (selectedAbility != null)
                {
                    inventory.EquipAbility(capturedIndex, selectedAbility);
                    selectedAbility = null;
                    UpdateSlotButtons();
                }
                else if (abilityController.GetAbility(capturedIndex) != null)
                {
                    // Click an occupied slot with nothing selected → unequip.
                    inventory.UnequipSlot(capturedIndex);
                    UpdateSlotButtons();
                }
            });
        }
    }

    // -------------------------------------------------------------------------
    // OWNED ABILITIES GRID
    // -------------------------------------------------------------------------

    void Rebuild()
    {
        if (ownedAbilitiesContainer == null || abilityCardPrefab == null) return;

        foreach (GameObject card in spawnedCards)
            Destroy(card);
        spawnedCards.Clear();

        if (inventory == null) return;

        IReadOnlyList<AbilityData> all = inventory.AllAbilities;
        if (all == null) return;

        foreach (AbilityData ability in all)
        {
            if (ability == null) continue;

            bool owned = inventory.OwnsAbility(ability);
            AbilityData captured = ability;

            GameObject card = Instantiate(abilityCardPrefab, ownedAbilitiesContainer);
            spawnedCards.Add(card);

            // Set icon.
            Image icon = card.GetComponent<Image>();
            if (icon != null && ability.icon != null)
                icon.sprite = ability.icon;
            if (icon != null)
                icon.raycastPadding = cardRaycastPadding;

            // Set name label.
            TextMeshProUGUI nameLabel = card.GetComponentInChildren<TextMeshProUGUI>();
            if (nameLabel != null)
                nameLabel.text = ability.abilityName;

            // Grey out unowned abilities.
            Color tint = owned ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.6f);
            //if (icon != null)      icon.color      = tint;
            if (nameLabel != null) nameLabel.color = tint;
            Image bg = card.GetComponent<Image>();
            //if (bg != null)        bg.color        = owned ? Color.white : new Color(0.2f, 0.2f, 0.2f, 0.5f);

            // Hover tooltip — attaches to the dedicated HoverZone child for precise bounds control.
            Transform hoverTarget = card.transform.Find("HoverZone");
            if (hoverTarget == null)
            {
                Debug.LogWarning($"[AbilityInventoryUI] Card '{card.name}' has no 'HoverZone' child — hover tooltip skipped.", card);
            }
            else
            {
                AbilityCardHover hover = hoverTarget.GetComponent<AbilityCardHover>() ?? hoverTarget.gameObject.AddComponent<AbilityCardHover>();
                hover.Setup(ability);
            }

            // Only owned abilities are clickable.
            Button btn = card.GetComponent<Button>() ?? card.AddComponent<Button>();
            btn.interactable = owned;
            if (owned)
            {
                btn.onClick.AddListener(() =>
                {
                    selectedAbility = captured;
                    HighlightSelected();
                });
            }
        }

        UpdateSlotButtons();
    }

    private void HighlightSelected()
    {
        IReadOnlyList<AbilityData> all = inventory.AllAbilities;
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            AbilityData cardAbility = (all != null && i < all.Count) ? all[i] : null;
            Image bg = spawnedCards[i].GetComponent<Image>();
            if (bg != null)
                bg.color = (cardAbility == selectedAbility) ? new Color(0.6f, 1f, 0.6f) : Color.white;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WeaponInventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerWeaponInventory inventory;

    [Header("Equipped Weapon Panel")]
    [SerializeField] private Image equippedWeaponImage;
    [SerializeField] private TextMeshProUGUI equippedWeaponName;
    [SerializeField] private TextMeshProUGUI equippedDamageText;
    [SerializeField] private TextMeshProUGUI equippedSpeedText;

    [Header("Owned Weapons Grid")]
    [SerializeField] private RectTransform ownedWeaponsContainer;
    [SerializeField] private GameObject weaponCardPrefab;
    [SerializeField] private Vector4 cardRaycastPadding = new Vector4(-12, -12, -12, -12);

    private readonly List<GameObject> spawnedCards = new List<GameObject>();

    void Awake()
    {
        if (inventory == null)
            inventory = FindFirstObjectByType<PlayerWeaponInventory>();
    }

    void OnEnable()
    {
        if (inventory != null)
            inventory.OnWeaponInventoryChanged += Rebuild;

        Rebuild();
    }

    void OnDisable()
    {
        if (inventory != null)
            inventory.OnWeaponInventoryChanged -= Rebuild;

        WeaponTooltipUI.Instance?.Hide();
    }

    void RefreshEquippedPanel()
    {
        WeaponData w = inventory != null ? inventory.equippedWeapon : null;

        if (equippedWeaponImage != null)
        {
            equippedWeaponImage.sprite = w?.icon;
            equippedWeaponImage.enabled = w?.icon != null;
        }

        if (equippedWeaponName != null)
            equippedWeaponName.text = w != null ? w.weaponName : "None";

        if (equippedDamageText != null)
            equippedDamageText.text = w != null ? $"Damage: {w.baseWeaponDamage}" : "Damage: —";

        if (equippedSpeedText != null)
            equippedSpeedText.text = w != null ? $"Speed: {w.baseSwingSpeed:0.##}x" : "Speed: —";
    }

    void Rebuild()
    {
        RefreshEquippedPanel();

        if (ownedWeaponsContainer == null || weaponCardPrefab == null) return;

        foreach (GameObject card in spawnedCards)
            Destroy(card);
        spawnedCards.Clear();

        if (inventory == null) return;

        foreach (WeaponData weapon in inventory.OwnedWeapons)
        {
            if (weapon == null) continue;

            WeaponData captured = weapon;
            bool isEquipped = inventory.equippedWeapon == weapon;

            GameObject card = Instantiate(weaponCardPrefab, ownedWeaponsContainer);
            spawnedCards.Add(card);

            // Set icon.
            Image icon = card.GetComponent<Image>();
            if (icon != null && weapon.icon != null)
                icon.sprite = weapon.icon;
            if (icon != null)
                icon.raycastPadding = cardRaycastPadding;

            // Set name label.
            TextMeshProUGUI nameLabel = card.GetComponentInChildren<TextMeshProUGUI>();
            if (nameLabel != null)
                nameLabel.text = weapon.weaponName;

            // Highlight currently equipped weapon.
            if (icon != null)
                icon.color = isEquipped ? new Color(0.6f, 1f, 0.6f) : Color.white;

            // Hover tooltip — looks for HoverZone child first, falls back to card root.
            Transform hoverTarget = card.transform.Find("HoverZone");
            GameObject hoverGO = hoverTarget != null ? hoverTarget.gameObject : card;
            WeaponCardHover hover = hoverGO.GetComponent<WeaponCardHover>() ?? hoverGO.AddComponent<WeaponCardHover>();
            hover.Setup(weapon);

            // Click to equip.
            Button btn = card.GetComponent<Button>() ?? card.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                inventory.EquipWeapon(captured);
                Rebuild(); // Refresh highlights
            });
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactable loot chest - opens on E press and launches items in a forward-facing arc.
// Uses a HashSet to avoid duplicating the same weapon or ability in one drop.
public class Chest : MonoBehaviour
{
    [SerializeField] private ChestData chestData;
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject interactPromptPrefab;

    [Header("Audio")]
    [SerializeField] private AudioClip openClip;
    [SerializeField] private AudioClip lootSpawnClip;

    [Header("Loot")]
    [Tooltip("Empty child GO placed inside the chest opening — loot launches from here.")]
    [SerializeField] private Transform lootSpawnPoint;

    [Header("Pickup Prefab Overrides (optional — falls back to GameManager)")]
    [SerializeField] private GameObject weaponPickupPrefab;
    [SerializeField] private GameObject abilityCardPickupPrefab;

    private bool isOpened = false;
    private bool playerInRange = false;
    private PlayerInput playerInput;
    private GameObject promptInstance;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = true;
        playerInput = other.GetComponentInParent<PlayerInput>() ?? other.GetComponent<PlayerInput>();

        if (interactPromptPrefab != null)
        {
            promptInstance = Instantiate(interactPromptPrefab, transform.position + Vector3.up * 2.5f, Quaternion.identity, transform);
            TMPro.TextMeshProUGUI label = promptInstance.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (label != null) label.text = "Open (E)";
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = false;
        playerInput = null;

        if (promptInstance != null)
        {
            Destroy(promptInstance);
            promptInstance = null;
        }
    }

    void Update()
    {
        if (isOpened || !playerInRange || playerInput == null) return;
        Character character = playerInput.GetComponent<Character>();
        if (character != null && character.isFlying) return;

        if (playerInput.actions["Interact"].WasPressedThisFrame())
            Open();
    }

    private void Open()
    {
        isOpened = true;
        if (openClip != null) AudioSource.PlayClipAtPoint(openClip, transform.position);

        if (animator != null)
            animator.SetTrigger("Open");

        if (promptInstance != null)
        {
            Destroy(promptInstance);
            promptInstance = null;
        }

        SpawnLoot();
    }

    private void SpawnLoot()
    {
        if (chestData == null) return;

        GameObject weapPrefab = weaponPickupPrefab      != null ? weaponPickupPrefab      : GameManager.instance?.weaponPickupPrefab;
        GameObject abilPrefab = abilityCardPickupPrefab != null ? abilityCardPickupPrefab : GameManager.instance?.abilityCardPickupPrefab;

        int count = Mathf.Max(1, chestData.numItemsToDrop);

        // Launch origin: use lootSpawnPoint if assigned, otherwise chest centre
        Vector3 launchOrigin = lootSpawnPoint != null
            ? lootSpawnPoint.position
            : transform.position + Vector3.up * 0.5f;

        var usedWeapons   = new HashSet<WeaponData>();
        var usedAbilities = new HashSet<AbilityData>();

        for (int i = 0; i < count; i++)
        {
            // Fan items in a forward-facing arc so they land in front of the chest
            float angle      = count > 1 ? -((count - 1) * 30f / 2f) + (30f * i) : 0f;
            Vector3 offset   = Quaternion.Euler(0f, angle, 0f) * transform.forward * 1.8f;
            Vector3 landingPos = transform.position + offset + Vector3.up * 0.1f;

            bool hasWeapons   = chestData.possibleWeapons  != null && chestData.possibleWeapons.Length  > 0;
            bool hasAbilities = chestData.possibleAbilities != null && chestData.possibleAbilities.Length > 0;

            bool spawnWeapon = Random.value < chestData.weaponDropWeight && hasWeapons;

            if (spawnWeapon)
            {
                if (weapPrefab == null) continue;
                WeaponData weapon = PickUnused(chestData.possibleWeapons, usedWeapons);
                if (weapon == null) continue;
                usedWeapons.Add(weapon);
                GameObject go = Instantiate(weapPrefab, launchOrigin, Quaternion.identity);
                WeaponPickup pickup = go.GetComponent<WeaponPickup>();
                pickup?.Setup(weapon);
                pickup?.Launch(landingPos);
                if (lootSpawnClip != null) AudioSource.PlayClipAtPoint(lootSpawnClip, launchOrigin);
            }
            else
            {
                if (abilPrefab == null || !hasAbilities) continue;
                AbilityData ability = PickUnused(chestData.possibleAbilities, usedAbilities);
                if (ability == null) continue;
                usedAbilities.Add(ability);
                GameObject go = Instantiate(abilPrefab, launchOrigin, Quaternion.identity);
                AbilityCardPickup pickup = go.GetComponent<AbilityCardPickup>();
                pickup?.Setup(ability);
                pickup?.Launch(landingPos);
                if (lootSpawnClip != null) AudioSource.PlayClipAtPoint(lootSpawnClip, launchOrigin);
            }
        }
    }

    private static T PickUnused<T>(T[] pool, HashSet<T> used) where T : class
    {
        // Build a list of candidates that haven't been chosen yet this drop
        var candidates = new List<T>(pool.Length);
        foreach (T item in pool)
            if (item != null && !used.Contains(item))
                candidates.Add(item);

        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }
}

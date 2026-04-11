using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

// Manages health, mana, and stamina for the player.
// Vitals are sized by PlayerStats and set via InitializeVitals - this class
// does not know about stat values directly.
public class HealthSystem : MonoBehaviour
{

    public static event Action OnPlayerDied;

    private float maxHealth;
    private float maxMana;
    private float maxStamina;

    private float currentHealth;
    private float currentMana;
    private float currentStamina;

    [Header("UI References")]
    [SerializeField] HealthBar playerHealthBar;
    [SerializeField] ManaBar playerManaBar;
    [SerializeField] StaminaBar playerStaminaBar;

    [Header("Audio")]
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip deathClip;

    [Header("Effects")]
    [SerializeField] GameObject hitVFX;
    [SerializeField] GameObject ragdoll;

    public GameObject playerSkin;

    Animator animator;

    private bool isDying = false;

    [Header("Stamina Recovery")]
    // Stamina exhaustion - once depleted, the player must recover to this threshold
    // before stamina-costing actions (sprint, jump) become available again.
    [SerializeField] private float staminaRecoveryPercent = 0.25f; // Must regen to this % of max before stamina actions re-enable
    private bool isStaminaExhausted = false;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    public void InitializeVitals(float newMaxHealth, float newMaxMana, float newMaxStamina, bool refillVitals = true)
    {
        maxHealth = newMaxHealth;
        maxMana = newMaxMana;
        maxStamina = newMaxStamina;

        // Heal to full only if requested (e.g., on level up)
        if (refillVitals)
        {
            currentHealth = maxHealth;
            currentMana = maxMana;
            currentStamina = maxStamina;
        }
        else
        {
            // Clamp current values to new max values without refilling
            currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
            currentMana = Mathf.Clamp(currentMana, 0, maxMana);
            currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);
        }

        // Update UI - always update current values to reflect clamped values
        if (playerHealthBar != null) 
        {
            playerHealthBar.SetMaxHP((int)maxHealth);
            playerHealthBar.SetHP((int)currentHealth);
        }
        if (playerManaBar != null) 
        {
            playerManaBar.SetMaxMana((int)maxMana);
            playerManaBar.SetMana((int)currentMana);
        }
        if (playerStaminaBar != null) 
        {
            playerStaminaBar.SetMaxStamina(maxStamina);
            playerStaminaBar.SetStamina(currentStamina);
        }
    }

    public bool TryUseStamina(float amount)
    {
        if (currentStamina >= amount)
        {
            currentStamina -= amount;
            if (playerStaminaBar != null) playerStaminaBar.SetStamina(currentStamina);
            return true;
        }
        isStaminaExhausted = true;
        return false;
    }

    public void RegenerateStamina(float amount)
    {
        currentStamina += amount;
        currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);
        if (isStaminaExhausted && currentStamina >= maxStamina * staminaRecoveryPercent)
            isStaminaExhausted = false;
        if (playerStaminaBar != null) playerStaminaBar.SetStamina(currentStamina);
    }

    public float GetCurrentStamina() { return currentStamina; }
    public bool IsStaminaFull() { return currentStamina >= maxStamina; }
    public bool IsStaminaExhausted() => isStaminaExhausted;

    public bool TryUseMana(float amount)
    {
        if (currentMana >= amount)
        {
            currentMana -= amount;
            if (playerManaBar != null) playerManaBar.SetMana((int)currentMana);
            return true;
        }
        return false;
    }

    public void RegenerateMana(float amount)
    {
        if (currentMana >= maxMana)
        {
            return;
        }

        currentMana += amount;
        currentMana = Mathf.Clamp(currentMana, 0, maxMana); // Don't go over max

        if (playerManaBar != null)
        {
            playerManaBar.SetMana((int)currentMana);
        }
    }

    public bool IsManaFull()
    {
        return currentMana >= maxMana;
    }



    public void RegenerateHealth(float amount)
    {
        if (currentHealth >= maxHealth)
        {
            return;
        }

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth); // Don't go over max

        if (playerHealthBar != null)
        {
            playerHealthBar.SetHP((int)currentHealth);
        }
    }

    public bool IsHealthFull() => currentHealth >= maxHealth;
    public bool IsDead => isDying;

    public void FullHeal()
    {
        isDying = false;
        currentHealth = maxHealth;
        currentMana = maxMana;
        currentStamina = maxStamina;
        
        if (playerHealthBar != null) playerHealthBar.SetHP((int)currentHealth);
        if (playerManaBar != null) playerManaBar.SetMana((int)currentMana);
        if (playerStaminaBar != null) playerStaminaBar.SetStamina(currentStamina);
    }


    public void TakeDamage(float damageAmount)
    {
        if (isDying) return;
        currentHealth -= damageAmount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        animator.SetTrigger("damage");

        if (hurtClip != null) AudioSource.PlayClipAtPoint(hurtClip, transform.position);
        if (playerHealthBar != null) playerHealthBar.SetHP((int)currentHealth);
        if (currentHealth <= 0 && !isDying)
        {
            isDying = true;
            Die();

        }  
    }

    void Die()
    {
        if (deathClip != null) AudioSource.PlayClipAtPoint(deathClip, transform.position);
        Instantiate(ragdoll, transform.position, transform.rotation);

        OnPlayerDied?.Invoke();

        CharacterController controller = GetComponent<CharacterController>();
        if (controller != null)
            controller.enabled = false;

        Character character = GetComponent<Character>();
        if (character != null)
            character.enabled = false; 

        if (playerSkin != null)
        {
            playerSkin.SetActive(false);
        }
        else
        {
            Debug.LogError("Player 'Skin' is not assigned in HealthSystem's Inspector!");
        }
    }

    public void HitVFX(Vector3 hitPoint)
    {
        GameObject hitInstance = Instantiate(hitVFX, hitPoint, Quaternion.identity);
    }

    public VitalsSaveData GetVitalsSaveData()
    {
        return new VitalsSaveData
        {
            currentHealth  = currentHealth,
            currentMana    = currentMana,
            currentStamina = currentStamina
        };
    }

    public void LoadVitals(VitalsSaveData data)
    {
        currentHealth  = Mathf.Clamp(data.currentHealth,  0, maxHealth);
        currentMana    = Mathf.Clamp(data.currentMana,    0, maxMana);
        currentStamina = Mathf.Clamp(data.currentStamina, 0, maxStamina);

        if (playerHealthBar  != null) playerHealthBar.SetHP((int)currentHealth);
        if (playerManaBar    != null) playerManaBar.SetMana((int)currentMana);
        if (playerStaminaBar != null) playerStaminaBar.SetStamina(currentStamina);
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class ShadowRagdoll : MonoBehaviour
{
    [Tooltip("World-space UI canvas prefab showing 'Arise (E)' prompt. Should have a TextMeshProUGUI child named 'Label'.")]
    public GameObject arisePromptPrefab;

    private EnemyData _enemyData;
    private GameObject _player;
    private ShadowArmy _shadowArmy;
    private Animator _playerAnimator;
    private AbilityController _abilityController;

    private int _attemptsRemaining = 3;
    private bool _extractionStarted = false;
    private float _holdTimer = 0f;
    private const float HoldRequired = 1f;   // seconds of hold per attempt
    private const float InteractRange = 3f;

    private GameObject _promptInstance;
    private TextMeshProUGUI _promptLabel;
    private Coroutine _lifetimeCoroutine;
    private GameObject _auraInstance;

    public void Setup(EnemyData data, GameObject player)
    {
        _enemyData = data;
        _player = player;

        if (player != null)
        {
            _shadowArmy = player.GetComponent<ShadowArmy>();
            if (_shadowArmy != null)
                arisePromptPrefab = _shadowArmy.arisePromptPrefab;

            Character character = player.GetComponent<Character>();
            if (character != null)
                _playerAnimator = character.animator;

            _abilityController = player.GetComponent<AbilityController>();
        }

        _lifetimeCoroutine = StartCoroutine(LifetimeRoutine());
        SpawnPrompt();
    }

    void Update()
    {
        if (_player == null) return;

        float dist = Vector3.Distance(_player.transform.position, transform.position);
        bool inRange = dist <= InteractRange;

        bool canArise = inRange && HasShadowSummonEquipped();
        UpdatePromptVisibility(canArise);

        if (!canArise)
        {
            if (_holdTimer > 0f) { _holdTimer = 0f; UpdatePromptProgress(0f); DestroyAura(); }
            return;
        }

        // Read the Interact action from the player's PlayerInput.
        PlayerInput pi = _player.GetComponent<PlayerInput>();
        bool holdingE = pi != null && pi.actions["Interact"].IsPressed();

        if (holdingE)
        {
            // First press: cancel the auto-destroy timer.
            if (!_extractionStarted)
            {
                _extractionStarted = true;
                if (_lifetimeCoroutine != null)
                {
                    StopCoroutine(_lifetimeCoroutine);
                    _lifetimeCoroutine = null;
                }
            }

            // Spawn aura on first frame of hold.
            if (_auraInstance == null && _shadowArmy != null && _shadowArmy.shadowAuraPrefab != null)
            {
                _auraInstance = Instantiate(_shadowArmy.shadowAuraPrefab, transform);
                _auraInstance.transform.localPosition = Vector3.zero;
                _auraInstance.transform.localRotation = Quaternion.identity;
            }

            _holdTimer += Time.deltaTime;
            UpdatePromptProgress(_holdTimer / HoldRequired);

            if (_holdTimer >= HoldRequired)
            {
                _holdTimer = 0f;
                AttemptExtraction();
            }
        }
        else
        {
            if (_holdTimer > 0f)
            {
                _holdTimer = 0f;
                UpdatePromptProgress(0f);
                DestroyAura();
            }
        }
    }


    private void AttemptExtraction()
    {
        _playerAnimator?.SetTrigger("arise");
        DestroyAura();
        _attemptsRemaining--;

        bool success = _enemyData != null
                    && _enemyData.canBeShadowExtracted
                    && UnityEngine.Random.value <= _enemyData.shadowExtractionChance;

        Debug.Log($"[ShadowRagdoll] Extraction attempt on {(_enemyData != null ? _enemyData.name : "unknown")}. " +
                  $"Success={success}. Attempts left={_attemptsRemaining}");

        if (success)
        {
            if (_shadowArmy != null)
            {
                if (_shadowArmy.releasePuffPrefab != null)
                    Instantiate(_shadowArmy.releasePuffPrefab, transform.position, Quaternion.identity);
                _shadowArmy.AddShadow(_enemyData);
            }

            Destroy(gameObject);
            return;
        }

        if (_attemptsRemaining <= 0)
        {
            Destroy(gameObject);
            return;
        }

        // Update prompt to show remaining attempts.
        UpdatePromptText();
    }


    private void SpawnPrompt()
    {
        if (arisePromptPrefab == null) return;

        Vector3 promptPos = transform.position + Vector3.up * 2f;
        _promptInstance = Instantiate(arisePromptPrefab, promptPos, Quaternion.identity);
        _promptInstance.transform.SetParent(transform);   // follows ragdoll
        _promptInstance.SetActive(false);

        _promptLabel = _promptInstance.GetComponentInChildren<TextMeshProUGUI>();
        UpdatePromptText();
    }

    private void UpdatePromptVisibility(bool inRange)
    {
        if (_promptInstance != null)
            _promptInstance.SetActive(inRange);
    }

    private void UpdatePromptText()
    {
        if (_promptLabel == null) return;
        _promptLabel.text = $"Arise (E)\nAttempts: {_attemptsRemaining}";
    }

    private void UpdatePromptProgress(float t)
    {
        if (_promptLabel == null) return;
        int bars = Mathf.RoundToInt(t * 10);
        string progress = new string('|', bars).PadRight(10, '.');
        _promptLabel.text = $"Arise (E) [{progress}]\nAttempts: {_attemptsRemaining}";
    }

    private bool HasShadowSummonEquipped()
    {
        if (_abilityController == null) return false;
        AbilityData[] abilities = _abilityController.GetAbilities();
        if (abilities == null) return false;
        foreach (AbilityData a in abilities)
            if (a is ShadowSummonData) return true;
        return false;
    }

    private void DestroyAura()
    {
        if (_auraInstance != null)
        {
            Destroy(_auraInstance);
            _auraInstance = null;
        }
    }


    private IEnumerator LifetimeRoutine()
    {
        yield return new WaitForSeconds(10f);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        // Prompt and aura are parented so they are destroyed automatically,
        // but guard in case they were unparented somehow.
        if (_promptInstance != null)
            Destroy(_promptInstance);
        DestroyAura();
    }
}

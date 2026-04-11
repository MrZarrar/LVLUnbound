using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Attached at runtime to enemy ragdolls after death.
// Handles the hold-to-extract interaction: the player holds E up to 3 times,
// each attempt has a random chance to succeed. On success the enemy is added
// to ShadowArmy as a reserve shadow.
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
    private bool _waitingForRelease = false;
    private float _holdTimer = 0f;
    private const float HoldRequired = 1f;   // seconds of hold per attempt
    private const float InteractRange = 3f;

    private GameObject _promptInstance;
    private TextMeshProUGUI _promptLabel;
    private Coroutine _lifetimeCoroutine;
    private GameObject _auraInstance;

    private Vector3 _groundPosition;
    private Rigidbody[] _rigidbodies;
    private Coroutine _dropCoroutine;
    private const float RiseHeight = 0.3f;
    private const float DropDuration = 0.35f;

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

        _groundPosition = transform.position;
        _rigidbodies = GetComponentsInChildren<Rigidbody>();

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
            if (_holdTimer > 0f) { _holdTimer = 0f; UpdatePromptProgress(0f); DestroyAura(); StartDrop(); }
            return;
        }

        // Read the Interact action from the player's PlayerInput.
        PlayerInput pi = _player.GetComponent<PlayerInput>();
        Character flyCheck = _player.GetComponent<Character>();
        if (flyCheck != null && flyCheck.isFlying) return;
        bool holdingE = pi != null && pi.actions["Interact"].IsPressed();

        if (holdingE)
        {
            // Block if the player hasn't released E since the last failed attempt,
            // or if all attempts are exhausted.
            if (_waitingForRelease || _attemptsRemaining <= 0) return;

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

            if (_holdTimer == 0f)
                _playerAnimator?.SetTrigger("arise");

            _holdTimer += Time.deltaTime;

            // Float ragdoll upward proportional to hold progress.
            if (_dropCoroutine != null) { StopCoroutine(_dropCoroutine); _dropCoroutine = null; }
            SetKinematic(true);
            float riseT = Mathf.Clamp01(_holdTimer / HoldRequired);
            transform.position = Vector3.Lerp(_groundPosition, _groundPosition + Vector3.up * RiseHeight, riseT);

            UpdatePromptProgress(_holdTimer / HoldRequired);

            if (_holdTimer >= HoldRequired)
            {
                _holdTimer = 0f;
                AttemptExtraction();
            }
        }
        else
        {
            _waitingForRelease = false;   // player released — allow a fresh attempt
            if (_holdTimer > 0f)
            {
                _holdTimer = 0f;
                UpdatePromptProgress(0f);
                DestroyAura();
                StartDrop();
            }
        }
    }


    private void AttemptExtraction()
    {
        DestroyAura();
        _attemptsRemaining--;

        bool success = _enemyData != null
                    && _enemyData.canBeShadowExtracted
                    && UnityEngine.Random.value <= _enemyData.shadowExtractionChance;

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
            StartDrop(destroyAfter: true);
            return;
        }

        _waitingForRelease = true;   // player must re-press E for the next attempt
        StartDrop();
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

    private void StartDrop(bool destroyAfter = false)
    {
        if (_dropCoroutine != null) StopCoroutine(_dropCoroutine);
        _dropCoroutine = StartCoroutine(DropRoutine(destroyAfter));
    }

    private IEnumerator DropRoutine(bool destroyAfter)
    {
        Vector3 startPos = transform.position;
        float elapsed = 0f;
        while (elapsed < DropDuration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(startPos, _groundPosition, elapsed / DropDuration);
            yield return null;
        }
        transform.position = _groundPosition;
        SetKinematic(false);
        _dropCoroutine = null;
        if (destroyAfter) Destroy(gameObject);
    }

    private void SetKinematic(bool value)
    {
        foreach (Rigidbody rb in _rigidbodies)
            if (rb != null) rb.isKinematic = value;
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

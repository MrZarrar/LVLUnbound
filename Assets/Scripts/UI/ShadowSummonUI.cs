using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// UI panel for managing the shadow army - shows reserve (undeployed) and active
// (summoned) shadows as card grids. Select a reserve card and use the spinner
// to choose how many to summon at once.
public class ShadowSummonUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ShadowArmy shadowArmy;

    [Header("Containers")]
    [SerializeField] private RectTransform reserveContainer;
    [SerializeField] private RectTransform activeContainer;

    [Header("Prefab")]
    [SerializeField] private GameObject shadowCardPrefab;
    [SerializeField] private Sprite fallbackIcon;

    [Header("Spinner")]
    [SerializeField] private GameObject spinnerRow;
    [SerializeField] private Button spinnerMinusButton;
    [SerializeField] private Button spinnerPlusButton;
    [SerializeField] private Button spinnerMaxButton;
    [SerializeField] private TextMeshProUGUI spinnerLabel;

    [Header("Action Buttons")]
    [SerializeField] private Button summonButton;
    [SerializeField] private Button summonAllButton;
    [SerializeField] private Button releaseButton;
    [SerializeField] private Button releaseAllButton;

    private readonly List<GameObject> _reserveCards = new List<GameObject>();
    private readonly List<GameObject> _activeCards  = new List<GameObject>();

    private ShadowRecord _selectedReserve;
    private EnemyData    _selectedActiveType;
    private int          _spinnerValue = 1;

    private static readonly Color SelectedTint   = new Color(0.5f, 1f, 0.5f);
    private static readonly Color UnselectedTint = Color.white;


    void Awake()
    {
        if (shadowArmy == null)
            shadowArmy = FindFirstObjectByType<ShadowArmy>();

        WireSpinnerButtons();
        WireActionButtons();
    }

    void OnEnable()
    {
        if (shadowArmy != null)
            shadowArmy.OnArmyChanged += Rebuild;
        Rebuild();
    }

    void OnDisable()
    {
        if (shadowArmy != null)
            shadowArmy.OnArmyChanged -= Rebuild;

        _selectedReserve    = null;
        _selectedActiveType = null;
        ShadowTooltipUI.Instance?.Hide();
    }


    private void Rebuild()
    {
        BuildReserveCards();
        BuildActiveCards();
        RefreshSelection();
    }

    private void BuildReserveCards()
    {
        ClearCards(_reserveCards);
        if (shadowArmy == null || reserveContainer == null || shadowCardPrefab == null) return;

        foreach (ShadowRecord record in shadowArmy.reserveShadows)
        {
            if (record == null || record.enemyData == null) continue;

            ShadowRecord captured = record;
            GameObject card = SpawnCard(reserveContainer, record.enemyData, record.count);
            _reserveCards.Add(card);

            Button btn = card.GetComponent<Button>();
            if (btn != null)
                btn.onClick.AddListener(() => SelectReserve(captured, card));
        }

        // Validate that the previously selected record still exists.
        if (_selectedReserve != null && !shadowArmy.reserveShadows.Contains(_selectedReserve))
        {
            _selectedReserve = null;
            _spinnerValue    = 1;
        }
    }

    private void BuildActiveCards()
    {
        ClearCards(_activeCards);
        if (shadowArmy == null || activeContainer == null || shadowCardPrefab == null) return;

        // Group active shadows by EnemyData.
        Dictionary<EnemyData, int> grouped = new Dictionary<EnemyData, int>();
        foreach (ShadowEnemy se in shadowArmy.activeShadows)
        {
            if (se == null || se.EnemyData == null) continue;
            grouped.TryGetValue(se.EnemyData, out int n);
            grouped[se.EnemyData] = n + 1;
        }

        foreach (var kvp in grouped)
        {
            EnemyData data    = kvp.Key;
            int       count   = kvp.Value;
            EnemyData captured = data;

            GameObject card = SpawnCard(activeContainer, data, count);
            _activeCards.Add(card);

            Button btn = card.GetComponent<Button>();
            if (btn != null)
                btn.onClick.AddListener(() => SelectActive(captured, card));
        }

        // Validate active selection.
        if (_selectedActiveType != null && !grouped.ContainsKey(_selectedActiveType))
            _selectedActiveType = null;
    }


    private GameObject SpawnCard(RectTransform container, EnemyData data, int count)
    {
        GameObject card = Instantiate(shadowCardPrefab, container);

        // Portrait — try a dedicated child first, fall back to the root Image.
        Image portrait = card.transform.Find("Portrait")?.GetComponent<Image>()
                      ?? card.GetComponent<Image>();
        if (portrait != null)
        {
            portrait.sprite  = data.icon != null ? data.icon : fallbackIcon;
            portrait.enabled = portrait.sprite != null;
        }

        // Count badge.
        TextMeshProUGUI countLabel = card.transform.Find("CountLabel")
                                        ?.GetComponent<TextMeshProUGUI>();
        if (countLabel != null)
            countLabel.text = $"x{count}";

        // Hover tooltip.
        Transform hoverZone = card.transform.Find("HoverZone");
        if (hoverZone != null)
        {
            ShadowCardHover hover = hoverZone.GetComponent<ShadowCardHover>()
                                ?? hoverZone.gameObject.AddComponent<ShadowCardHover>();
            hover.Setup(data);
        }

        return card;
    }


    private void SelectReserve(ShadowRecord record, GameObject card)
    {
        // Toggle off if already selected.
        if (_selectedReserve == record)
        {
            _selectedReserve = null;
            _spinnerValue    = 1;
        }
        else
        {
            _selectedReserve    = record;
            _selectedActiveType = null;
            _spinnerValue       = 1;
        }

        RefreshSelection();
    }

    private void SelectActive(EnemyData data, GameObject card)
    {
        if (_selectedActiveType == data)
            _selectedActiveType = null;
        else
        {
            _selectedActiveType = data;
            _selectedReserve    = null;
            _spinnerValue       = 1;
        }

        RefreshSelection();
    }

    private void RefreshSelection()
    {
        // Tint reserve cards.
        for (int i = 0; i < _reserveCards.Count && i < shadowArmy.reserveShadows.Count; i++)
        {
            Image bg = _reserveCards[i].GetComponent<Image>();
            if (bg != null)
                bg.color = (shadowArmy.reserveShadows[i] == _selectedReserve)
                         ? SelectedTint : UnselectedTint;
        }

        // Tint active cards.
        Dictionary<EnemyData, int> grouped = BuildActiveGrouped();
        int idx = 0;
        foreach (var kvp in grouped)
        {
            if (idx >= _activeCards.Count) break;
            Image bg = _activeCards[idx].GetComponent<Image>();
            if (bg != null)
                bg.color = (kvp.Key == _selectedActiveType) ? SelectedTint : UnselectedTint;
            idx++;
        }

        // Spinner.
        bool showSpinner = _selectedReserve != null;
        if (spinnerRow != null) spinnerRow.SetActive(showSpinner);
        if (showSpinner)
        {
            _spinnerValue = Mathf.Clamp(_spinnerValue, 1, _selectedReserve.count);
            UpdateSpinnerLabel();
        }

        // Button states.
        bool hasReserve = shadowArmy != null && shadowArmy.reserveShadows.Count > 0;
        bool hasActive  = shadowArmy != null && shadowArmy.activeShadows.Count  > 0;

        if (summonButton    != null) summonButton.interactable    = _selectedReserve    != null;
        if (releaseButton   != null) releaseButton.interactable   = _selectedActiveType != null;
        if (summonAllButton != null) summonAllButton.interactable  = hasReserve;
        if (releaseAllButton!= null) releaseAllButton.interactable = hasActive;
    }


    private void WireSpinnerButtons()
    {
        if (spinnerMinusButton != null)
            spinnerMinusButton.onClick.AddListener(() =>
            {
                if (_selectedReserve == null) return;
                _spinnerValue = Mathf.Max(1, _spinnerValue - 1);
                UpdateSpinnerLabel();
            });

        if (spinnerPlusButton != null)
            spinnerPlusButton.onClick.AddListener(() =>
            {
                if (_selectedReserve == null) return;
                _spinnerValue = Mathf.Min(_selectedReserve.count, _spinnerValue + 1);
                UpdateSpinnerLabel();
            });

        if (spinnerMaxButton != null)
            spinnerMaxButton.onClick.AddListener(() =>
            {
                if (_selectedReserve == null) return;
                _spinnerValue = _selectedReserve.count;
                UpdateSpinnerLabel();
            });
    }

    private void UpdateSpinnerLabel()
    {
        if (spinnerLabel != null)
            spinnerLabel.text = _spinnerValue.ToString();
    }


    private void WireActionButtons()
    {
        if (summonButton != null)
            summonButton.onClick.AddListener(() =>
            {
                if (_selectedReserve == null) return;
                shadowArmy.SummonShadows(_selectedReserve, _spinnerValue);
                _selectedReserve = null;
                _spinnerValue    = 1;
            });

        if (summonAllButton != null)
            summonAllButton.onClick.AddListener(() =>
            {
                if (shadowArmy == null) return;
                // Snapshot to avoid modifying list while iterating.
                List<ShadowRecord> snapshot = new List<ShadowRecord>(shadowArmy.reserveShadows);
                foreach (ShadowRecord r in snapshot)
                    if (r != null) shadowArmy.SummonShadows(r, r.count);
                _selectedReserve = null;
                _spinnerValue    = 1;
            });

        if (releaseButton != null)
            releaseButton.onClick.AddListener(() =>
            {
                if (_selectedActiveType == null || shadowArmy == null) return;
                List<ShadowEnemy> toRelease = new List<ShadowEnemy>();
                foreach (ShadowEnemy se in shadowArmy.activeShadows)
                    if (se != null && se.EnemyData == _selectedActiveType)
                        toRelease.Add(se);
                foreach (ShadowEnemy se in toRelease)
                    shadowArmy.ReleaseShadow(se);
                _selectedActiveType = null;
            });

        if (releaseAllButton != null)
            releaseAllButton.onClick.AddListener(() =>
            {
                if (shadowArmy == null) return;
                List<ShadowEnemy> snapshot = new List<ShadowEnemy>(shadowArmy.activeShadows);
                foreach (ShadowEnemy se in snapshot)
                    if (se != null) shadowArmy.ReleaseShadow(se);
                _selectedActiveType = null;
            });
    }


    private Dictionary<EnemyData, int> BuildActiveGrouped()
    {
        var grouped = new Dictionary<EnemyData, int>();
        if (shadowArmy == null) return grouped;
        foreach (ShadowEnemy se in shadowArmy.activeShadows)
        {
            if (se == null || se.EnemyData == null) continue;
            grouped.TryGetValue(se.EnemyData, out int n);
            grouped[se.EnemyData] = n + 1;
        }
        return grouped;
    }

    private static void ClearCards(List<GameObject> cards)
    {
        foreach (GameObject c in cards)
            if (c != null) Destroy(c);
        cards.Clear();
    }
}

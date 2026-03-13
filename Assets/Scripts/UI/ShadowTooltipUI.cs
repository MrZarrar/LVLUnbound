using UnityEngine;
using TMPro;

public class ShadowTooltipUI : MonoBehaviour
{
    public static ShadowTooltipUI Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI detailText;
    [SerializeField] private RectTransform tooltipRect;

    [SerializeField] private Vector2 cursorOffset = new Vector2(16f, -16f);

    private Canvas _canvas;
    private RectTransform _canvasRect;

    void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);
    }

    public void Show(EnemyData data)
    {
        if (data == null) return;

        if (nameText != null)
            nameText.text = data.name;

        if (detailText != null)
        {
            string attackType = data.hasMeleeAttack && data.hasRangedAttack ? "Melee + Ranged"
                              : data.hasRangedAttack                        ? "Ranged"
                              : "Melee";
            string special = data.specialAbility != SpecialAbility.None
                           ? data.specialAbility.ToString()
                           : "—";
            detailText.text = $"Type: {attackType}\nSpecial: {special}\nMana/s: {data.shadowManaPerSecond:F1}";
        }

        gameObject.SetActive(true);
        UpdatePosition();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    void Update()
    {
        if (gameObject.activeSelf)
            UpdatePosition();
    }

    private void UpdatePosition()
    {
        if (tooltipRect == null) return;

        EnsureCanvasRef();
        if (_canvas == null || _canvasRect == null) return;

        Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Camera.main;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _canvasRect,
            (Vector2)Input.mousePosition + cursorOffset,
            cam,
            out Vector2 localPos);

        tooltipRect.anchoredPosition = localPos;

        Canvas.ForceUpdateCanvases();
        Vector2 size       = tooltipRect.rect.size;
        Vector2 canvasSize = _canvasRect.rect.size;

        localPos.x = Mathf.Clamp(localPos.x, -canvasSize.x * 0.5f, canvasSize.x * 0.5f - size.x);
        localPos.y = Mathf.Clamp(localPos.y, -canvasSize.y * 0.5f + size.y, canvasSize.y * 0.5f);
        tooltipRect.anchoredPosition = localPos;
    }

    private void EnsureCanvasRef()
    {
        if (_canvas != null) return;
        _canvas     = GetComponentInParent<Canvas>();
        _canvasRect = _canvas != null ? _canvas.GetComponent<RectTransform>() : null;
    }
}

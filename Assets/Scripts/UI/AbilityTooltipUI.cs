using UnityEngine;
using TMPro;

public class AbilityTooltipUI : MonoBehaviour
{
    public static AbilityTooltipUI Instance { get; private set; }

    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private RectTransform tooltipRect;

    [Tooltip("Pixel offset from the cursor so the tooltip doesn't sit directly under it.")]
    [SerializeField] private Vector2 cursorOffset = new Vector2(16f, -16f);

    private Canvas _canvas;
    private RectTransform _canvasRect;

    void Awake()
    {
        Instance = this;
        gameObject.SetActive(false);
    }

    public void Show(AbilityData ability)
    {
        if (nameText != null)
            nameText.text = ability.abilityName;

        if (descriptionText != null)
            descriptionText.text = !string.IsNullOrEmpty(ability.description)
                ? ability.description
                : "No description available.";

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

        // Clamp so the tooltip never goes outside the canvas.
        Canvas.ForceUpdateCanvases();
        Vector2 size      = tooltipRect.rect.size;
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

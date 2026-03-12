using UnityEngine;
using TMPro;


/// <summary>
/// Singleton tooltip panel that shows an ability's name and description.
/// Follows the mouse cursor while visible.
///
/// HOW TO SET UP IN UNITY:
///   1. Inside your inventory Canvas, create a new Panel (name it "AbilityTooltip").
///      Give it a darker background (e.g. semi-transparent black Image).
///   2. Add this component to the panel root.
///   3. Add two TextMeshProUGUI children:
///        - "TooltipName"  — bold, slightly larger font. Assign to nameText.
///        - "TooltipDesc"  — normal weight, wrapping enabled. Assign to descriptionText.
///   4. Set the panel's RectTransform pivot to (0, 1) — top-left — so it expands
///      right/downward from the cursor.
///   5. Add a ContentSizeFitter (Vertical Fit = Preferred Size) so it auto-sizes to text.
///   6. Assign the panel's own RectTransform to tooltipRect.
///   7. Disable the panel (SetActive false) by default.
///   8. Make sure this panel is last in the Canvas hierarchy so it renders on top.
/// </summary>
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

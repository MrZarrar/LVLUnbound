using UnityEngine;
using UnityEngine.UI;

// Custom MaskableGraphic that draws a four-point radar/diamond chart from stat values.
// Vertices are lerped in Update for smooth animation when stats change,
// and SetVerticesDirty() triggers a mesh rebuild only when a value actually moves.
public class StatsRadarChart : MaskableGraphic
{
    [SerializeField] private PlayerStats playerStats;

    [SerializeField] private float maxStatValue = 50f;
    [SerializeField] private float graphSize = 100f;

    private float currentStr, currentAgi, currentInt, currentVit;

    void Update()
    {
        if (playerStats == null) return;

        float lerpSpeed = 10f * Time.unscaledDeltaTime;

        float newStr = Mathf.Lerp(currentStr, playerStats.strength.GetValue(), lerpSpeed);
        float newAgi = Mathf.Lerp(currentAgi, playerStats.agility.GetValue(), lerpSpeed);
        float newInt = Mathf.Lerp(currentInt, playerStats.intelligence.GetValue(), lerpSpeed);
        float newVit = Mathf.Lerp(currentVit, playerStats.vitality.GetValue(), lerpSpeed);

        const float epsilon = 0.01f;
        bool changed = Mathf.Abs(newStr - currentStr) > epsilon
                    || Mathf.Abs(newAgi - currentAgi) > epsilon
                    || Mathf.Abs(newInt - currentInt) > epsilon
                    || Mathf.Abs(newVit - currentVit) > epsilon;

        currentStr = newStr;
        currentAgi = newAgi;
        currentInt = newInt;
        currentVit = newVit;

        if (changed)
            SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        float nStr = Mathf.Clamp01(currentStr / maxStatValue);
        float nAgi = Mathf.Clamp01(currentAgi / maxStatValue);
        float nInt = Mathf.Clamp01(currentInt / maxStatValue);
        float nVit = Mathf.Clamp01(currentVit / maxStatValue);


        Vector2 center = Vector2.zero;

        // Top (Strength)
        Vector2 pTop = new Vector2(0, nStr * graphSize);

        // Right (Agility)
        Vector2 pRight = new Vector2(nAgi * graphSize, 0);

        // Bottom (Intelligence) - Note negative Y
        Vector2 pBottom = new Vector2(0, -nInt * graphSize);

        // Left (Vitality) - Note negative X
        Vector2 pLeft = new Vector2(-nVit * graphSize, 0);

        vh.AddVert(center, color, Vector2.zero); // Index 0
        vh.AddVert(pTop, color, Vector2.zero);    // Index 1
        vh.AddVert(pRight, color, Vector2.zero);  // Index 2
        vh.AddVert(pBottom, color, Vector2.zero); // Index 3
        vh.AddVert(pLeft, color, Vector2.zero);   // Index 4

        // Center -> Top -> Right
        vh.AddTriangle(0, 1, 2);
        // Center -> Right -> Bottom
        vh.AddTriangle(0, 2, 3);
        // Center -> Bottom -> Left
        vh.AddTriangle(0, 3, 4);
        // Center -> Left -> Top
        vh.AddTriangle(0, 4, 1);
    }
}

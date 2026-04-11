using System.Collections;
using UnityEngine;

// World-space ability card pickup - applies the ability's icon to both sides of the card mesh
// via MaterialPropertyBlock to avoid creating extra material instances.
[RequireComponent(typeof(SphereCollider))]
public class AbilityCardPickup : MonoBehaviour
{
    [SerializeField] private MeshRenderer frontRenderer;
    [SerializeField] private MeshRenderer backRenderer;

    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float bobAmplitude  = 0.2f;
    [SerializeField] private float bobFrequency  = 1.5f;

    private AbilityData _ability;
    private float _startY;
    private bool _launched = false;
    private static readonly int MainTex = Shader.PropertyToID("_MainTex");

    public void Setup(AbilityData ability)
    {
        _ability = ability;
        _startY  = transform.position.y;

        if (ability == null || ability.icon == null) return;
        Texture2D tex = ability.icon.texture;
        ApplyTexture(frontRenderer, tex);
        ApplyTexture(backRenderer,  tex);
    }

    public void Launch(Vector3 landingPos, float arcHeight = 2f)
    {
        _launched = true;
        StartCoroutine(ArcToPosition(transform.position, landingPos, arcHeight));
    }

    private IEnumerator ArcToPosition(Vector3 start, Vector3 target, float arcHeight)
    {
        float duration = 0.55f;
        float elapsed  = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t     = Mathf.Clamp01(elapsed / duration);
            Vector3 pos = Vector3.Lerp(start, target, t);
            pos.y      += arcHeight * Mathf.Sin(t * Mathf.PI);
            transform.position = pos;
            yield return null;
        }
        transform.position = target;
        _startY   = target.y;
        _launched = false;
    }

    private void ApplyTexture(MeshRenderer r, Texture2D tex)
    {
        if (r == null) return;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetTexture(MainTex, tex);
        r.SetPropertyBlock(block);
    }

    void Update()
    {
        if (_launched) return;
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        Vector3 pos = transform.position;
        pos.y = _startY + Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
        transform.position = pos;
    }

    void OnTriggerEnter(Collider other)
    {
        if (_launched) return;
        if (!other.CompareTag("Player")) return;
        PlayerAbilityInventory inv = other.GetComponent<PlayerAbilityInventory>();
        if (inv == null) return;
        inv.AcquireAbility(_ability);
        Destroy(gameObject);
    }
}

using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class AbilityCardPickup : MonoBehaviour
{
    [SerializeField] private MeshRenderer frontRenderer;
    [SerializeField] private MeshRenderer backRenderer;

    [SerializeField] private float rotationSpeed = 90f;   // degrees per second
    [SerializeField] private float bobAmplitude  = 0.2f;  // world units
    [SerializeField] private float bobFrequency  = 1.5f;  // cycles per second

    private AbilityData _ability;
    private float _startY;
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
        // Spin around Y axis.
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

        // Bob up and down.
        Vector3 pos = transform.position;
        pos.y = _startY + Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
        transform.position = pos;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerAbilityInventory inv = other.GetComponent<PlayerAbilityInventory>();
        if (inv == null) return;

        inv.AcquireAbility(_ability);
        Destroy(gameObject);
    }
}

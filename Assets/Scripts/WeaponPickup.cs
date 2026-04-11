using System.Collections;
using UnityEngine;

// World-space weapon pickup that bobs and rotates to draw attention.
// Arcs from the chest spawn point to its landing position, then idles until collected.
[RequireComponent(typeof(SphereCollider))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float bobAmplitude  = 0.2f;
    [SerializeField] private float bobFrequency  = 1.5f;

    private WeaponData _weapon;
    private float _startY;
    private bool _launched = false;

    public void Setup(WeaponData weapon)
    {
        _weapon = weapon;
        _startY = transform.position.y;

        if (weapon?.weaponPrefab != null)
        {
            GameObject model = Instantiate(weapon.weaponPrefab, transform);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            DamageDealer dd = model.GetComponentInChildren<DamageDealer>();
            if (dd != null) dd.enabled = false;

            foreach (Collider col in model.GetComponentsInChildren<Collider>())
                col.enabled = false;
        }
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
        PlayerWeaponInventory inv = other.GetComponent<PlayerWeaponInventory>();
        if (inv == null) return;
        inv.AcquireWeapon(_weapon);
        Destroy(gameObject);
    }
}

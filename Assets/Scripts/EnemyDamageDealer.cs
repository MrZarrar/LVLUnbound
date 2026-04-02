using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Collider))]
public class EnemyDamageDealer : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioClip swingClip;
    [SerializeField] private AudioClip hitClip;

    [Header("VFX")]
    [SerializeField] private GameObject slashVFX;
    [SerializeField] private float vfxDuration = 0.5f;

    private float weaponDamage = 1f;
    private string _targetTag = "Player";
    private Collider hitboxCollider;
    private List<Collider> collidersAlreadyHit = new List<Collider>();

    void Start()
    {
        hitboxCollider = GetComponent<Collider>();
        hitboxCollider.isTrigger = true;
        hitboxCollider.enabled = false;
    }

    public void Setup(EnemyData data)
    {
        this.weaponDamage = data.meleeWeaponDamage;
    }

    public void Setup(float damage)
    {
        this.weaponDamage = damage;
    }

    public void SetTargetTag(string tag)
    {
        _targetTag = tag;
    }

    public void StartDealDamage()
    {
        collidersAlreadyHit.Clear();
        hitboxCollider.enabled = true;
        if (swingClip != null) AudioSource.PlayClipAtPoint(swingClip, transform.position);

        if (slashVFX != null)
        {
            GameObject vfx = Instantiate(slashVFX, transform.position, transform.rotation);
            vfx.transform.SetParent(transform);
            vfx.transform.localPosition = Vector3.zero;
            Destroy(vfx, vfxDuration);
        }
    }

    public void EndDealDamage()
    {
        hitboxCollider.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(_targetTag) && !collidersAlreadyHit.Contains(other))
        {
            collidersAlreadyHit.Add(other);

            if (other.TryGetComponent(out Enemy enemy))
            {
                enemy.TakeDamage(weaponDamage);
                Debug.Log($"Shadow dealt {weaponDamage} damage to {other.name}");
            }
            else if (other.TryGetComponent(out HealthSystem health))
            {
                Vector3 hitPoint = other.ClosestPoint(transform.position);
                health.TakeDamage(weaponDamage);
                health.HitVFX(hitPoint);
                if (hitClip != null) AudioSource.PlayClipAtPoint(hitClip, hitPoint);
                Debug.Log($"Enemy dealt {weaponDamage} damage to {other.name}");
            }
        }
    }
}
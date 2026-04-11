using UnityEngine;
using System.Collections.Generic;

// Generic projectile shared by the player's mana blast and all ranged enemies.
// The caster calls Setup() to inject damage, target layer, and speed before the
// first physics frame so the projectile never has an uninitialized tick.
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class Projectiles : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private bool destroyOnHit = true;

    [Header("Audio")]
    [SerializeField] private AudioClip launchClip;
    [SerializeField] private AudioClip hitClip;

    [Header("Effects")]
    [SerializeField] private GameObject hitVFX;

    private Rigidbody rb;
    private float damage;
    private float speed; 
    private int targetLayer;
    private int playerLayer;
    private int enemyLayer;
    private Collider[] ownerColliders;

    private List<Component> targetsAlreadyHit = new List<Component>();

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        GetComponent<Collider>().isTrigger = true;

        playerLayer = LayerMask.NameToLayer("Player");
        enemyLayer = LayerMask.NameToLayer("Enemy");
    }

    public void Setup(float newDamage, int newTargetLayer, Collider[] owners, float newSpeed)
    {
        this.damage = newDamage;
        this.targetLayer = newTargetLayer;
        this.ownerColliders = owners;
        this.speed = newSpeed;

        if (owners != null)
        {
            Collider myCollider = GetComponent<Collider>();
            foreach (Collider col in owners)
            {
                if (col != null)
                {
                    Physics.IgnoreCollision(myCollider, col);
                }
            }
        }
    }


    void Start()
    {
        rb.linearVelocity = transform.forward * speed;
        Destroy(gameObject, lifetime);
        if (launchClip != null) AudioSource.PlayClipAtPoint(launchClip, transform.position);
    }

    void OnTriggerEnter(Collider other)
    {
        int hitLayer = other.gameObject.layer;

        if (hitLayer == targetLayer)
        {
            Enemy enemy = other.GetComponentInParent<Enemy>();
            HealthSystem player = other.GetComponentInParent<HealthSystem>();

            if (enemy != null)
            {
                if (targetsAlreadyHit.Contains(enemy)) return;
                targetsAlreadyHit.Add(enemy);

                enemy.TakeDamage(damage);
                enemy.HitVFX(transform.position);
            }

            else if (player != null)
            {
                if (targetsAlreadyHit.Contains(player)) return;
                targetsAlreadyHit.Add(player);

                player.TakeDamage(damage);
                player.HitVFX(transform.position);
            }

                if (destroyOnHit) DestroyProjectile();
            }
            else if (!other.isTrigger && hitLayer != playerLayer && hitLayer != enemyLayer)
            {
                if (destroyOnHit) DestroyProjectile();
            }
        }

        void DestroyProjectile()
        {
            rb.linearVelocity = Vector3.zero;
            if (hitClip != null) AudioSource.PlayClipAtPoint(hitClip, transform.position);

            if (hitVFX != null)
            {
                Instantiate(hitVFX, transform.position, Quaternion.identity);
            }

            Destroy(gameObject);
        }
    }

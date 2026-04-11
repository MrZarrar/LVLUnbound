using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Companion AI spawned from ShadowArmy.SummonShadows().
// Targets the nearest enemy in the scene, chases and attacks using
// the same stats as the original enemy it was extracted from.
public class ShadowEnemy : MonoBehaviour
{
    public float ManaPerSecond { get; private set; }
    public EnemyData EnemyData { get; private set; }

    private ShadowArmy _shadowArmy;
    private NavMeshAgent _agent;
    private Animator _animator;

    private GameObject _target;
    private float _health;

    private float _meleeTimer;
    private float _rangedTimer;
    private bool _isDying;

    private float _wanderTimer = 0f;
    private const float WanderInterval = 3f;
    private const float AggroRange = 50f;  // distance at which shadow notices enemies

    private float _targetSearchTimer = 0f;
    private const float TargetSearchInterval = 0.3f;

    private Collider[] _cachedColliders;

    public void Setup(EnemyData data, ShadowArmy army, float manaPerSecond)
    {
        EnemyData = data;
        _shadowArmy = army;
        ManaPerSecond = manaPerSecond;

        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();

        _health = data.health;
        _meleeTimer = data.meleeAttackCD;   // ready to attack immediately
        _rangedTimer = data.rangedAttackCD;

        if (_agent != null)
        {
            _agent.enabled = true;
            _agent.speed = data.agentSpeed;
            _agent.stoppingDistance = data.stoppingDistance;
        }

        _cachedColliders = GetComponentsInChildren<Collider>();

        EnemyDamageDealer[] dealers = GetComponentsInChildren<EnemyDamageDealer>();
        foreach (EnemyDamageDealer dealer in dealers)
        {
            dealer.Setup(data);
            dealer.SetTargetTag("Enemy");
        }
    }

    void Update()
    {
        if (_isDying || _agent == null) return;

        if (_animator != null)
            _animator.SetFloat("speed", _agent.velocity.magnitude / Mathf.Max(_agent.speed, 0.01f));

        _meleeTimer += Time.deltaTime;
        _rangedTimer += Time.deltaTime;

        _targetSearchTimer += Time.deltaTime;
        if (_targetSearchTimer >= TargetSearchInterval)
        {
            _targetSearchTimer = 0f;
            _target = FindNearestEnemy();
        }

        if (_target != null)
            ChaseAndAttack();
        else
            Wander();
    }


    private void ChaseAndAttack()
    {
        transform.LookAt(_target.transform);
        float dist = Vector3.Distance(transform.position, _target.transform.position);

        // Melee
        if (EnemyData.hasMeleeAttack && dist <= EnemyData.meleeAttackRange && _meleeTimer >= EnemyData.meleeAttackCD)
        {
            _agent.isStopped = false;
            _agent.SetDestination(_target.transform.position);
            if (_animator != null) _animator.SetTrigger("attack");
            _meleeTimer = 0f;
            return;
        }

        // Ranged
        if (EnemyData.hasRangedAttack && dist <= EnemyData.rangedAttackRange && _rangedTimer >= EnemyData.rangedAttackCD)
        {
            _agent.isStopped = true;
            if (_animator != null) _animator.SetTrigger("rangedAttack");
            _rangedTimer = 0f;
            return;
        }

        // Chase
        _agent.isStopped = false;
        _agent.stoppingDistance = EnemyData.stoppingDistance;
        _agent.SetDestination(_target.transform.position);
    }

    private void Wander()
    {
        _wanderTimer += Time.deltaTime;
        if (_wanderTimer < WanderInterval) return;
        _wanderTimer = 0f;

        Vector3 randomDir = UnityEngine.Random.insideUnitSphere * 8f;
        randomDir += transform.position;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDir, out hit, 8f, NavMesh.AllAreas))
        {
            _agent.isStopped = false;
            _agent.speed = EnemyData.patrolSpeed;
            _agent.SetDestination(hit.position);
        }
    }

    public void SpawnProjectile()
    {
        if (_isDying || EnemyData.projectilePrefab == null || _target == null) return;

        Vector3 aimTarget = _target.transform.position + Vector3.up;
        Vector3 dir = (aimTarget - transform.position).normalized;
        Quaternion rot = Quaternion.LookRotation(dir);

        GameObject blast = Instantiate(EnemyData.projectilePrefab, transform.position + Vector3.up, rot);
        Projectiles proj = blast.GetComponent<Projectiles>();
        if (proj != null)
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            proj.Setup(EnemyData.rangedWeaponDamage, enemyLayer, _cachedColliders, EnemyData.projectileSpeed);
        }
    }


    public void TakeDamage(float amount)
    {
        if (_isDying) return;
        _health -= amount;
        if (_animator != null) _animator.SetTrigger("damage");

        if (_health <= 0f) Die();
    }

    private void Die()
    {
        if (_isDying) return;
        _isDying = true;

        _agent.enabled = false;

        if (_animator != null)
            _animator.SetTrigger("death");

        _shadowArmy?.OnShadowKilled(this);

        Destroy(gameObject, 2.5f);
    }


    private GameObject FindNearestEnemy()
    {
        GameObject nearest = null;
        float nearestSqrDist = AggroRange * AggroRange;

        var enemies = Enemy.AllEnemies;
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy e = enemies[i];
            if (e == null) continue;
            float sqrDist = (transform.position - e.transform.position).sqrMagnitude;
            if (sqrDist < nearestSqrDist)
            {
                nearestSqrDist = sqrDist;
                nearest = e.gameObject;
            }
        }
        return nearest;
    }
}

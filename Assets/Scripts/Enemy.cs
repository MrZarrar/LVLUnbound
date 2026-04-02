using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using System;

public class Enemy : MonoBehaviour
{
    [SerializeField] private EnemyData enemyData;

    [SerializeField] GameObject hitVFX;
    [SerializeField] GameObject ragdoll;
    [SerializeField] HealthBar healthBar;

    [Header("Audio")]
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip deathClip;
    [SerializeField] private AudioClip aggroClip;
    [SerializeField] private AudioClip[] footstepClips;

    [SerializeField] private EnemyDamageDealer leftHandDealer;
    [SerializeField] private EnemyDamageDealer rightHandDealer;
    [SerializeField] private Transform projectileSpawnPoint;
    [SerializeField] private LayerMask lineOfSightMask;

    private enum EnemyState { Patrolling, Chasing, Searching }
    private EnemyState currentState;

    // Attack evaluation — replaces the old rigid if/else melee-first chain.
    private enum AttackOption { None, Melee, Ranged }
    private AttackOption cachedBestAttack = AttackOption.None;

    [SerializeField] private float patrolRadius = 20f;

    private int XPDrop;
    private float meleeAttackCD, meleeAttackRange, meleeWeaponDamage;
    private float rangedAttackCD, rangedAttackRange, rangedWeaponDamage, projectileSpeed;
    private bool hasRangedAttack;
    private float agentChaseSpeed;
    private float agentPatrolSpeed;
    private float meleeTimePassed;
    private float rangedTimePassed;
    private float _damageStaggerCooldown = 0f;
    private const float StaggerInterval = 0.8f;
    private int playerLayer;
    private Collider[] allColliders;
    private float aggroRange;
    private float health;

    public static event Action OnEnemyDied;

    GameObject player;
    NavMeshAgent agent;
    Animator animator;

    private bool isDying = false;
    private float _speedMultiplier = 1f;
    private Coroutine _slowCoroutine;
    private bool hasMeleeAttack;

    // Index 0 in AbilityController is reserved for this enemy's special ability.
    private const int SpecialAbilitySlot = 0;
    private AbilityController abilityController;

    private bool isRepositioning = false;
    private float repositionTimer = 0f;
    private const float RepositionTimeout = 3f;


    private Vector3 lastSeenPosition;
    private bool hasLineOfSight = false;



    private float aiEvalTimer = 0f;
    private const float AIEvalInterval = 0.2f;


    private float searchTimer = 0f;
    private const float SearchDuration = 8f;
    private int searchAttempts = 0;
    private const int MaxSearchAttempts = 3;


    private Vector3 debug_LoS_Start;
    private Vector3 debug_LoS_Direction;
    private float debug_LoS_Distance;
    private float debug_LoS_Radius;
    private bool debug_LoS_Active = false;

    private float strafeTimer = 0f;
    private float strafeChangeInterval = 2f;
    private int strafeDirection = 1;


    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        player = GameObject.FindGameObjectWithTag("Player");

        playerLayer = LayerMask.NameToLayer("Player");
        allColliders = GetComponentsInChildren<Collider>();

        // Ragdoll bones on living enemies must be kinematic so the physics engine
        // does not push them when the player's CharacterController overlaps.
        // Death uses a separate ragdoll prefab, so this has no effect on death physics.
        foreach (Rigidbody rb in GetComponentsInChildren<Rigidbody>())
            rb.isKinematic = true;

        if (enemyData.spawnVFX != null)
        {
            Instantiate(enemyData.spawnVFX, transform.position, transform.rotation);
        }

        health = enemyData.health;

        hasMeleeAttack = enemyData.hasMeleeAttack;
        meleeAttackCD = enemyData.meleeAttackCD;
        meleeAttackRange = enemyData.meleeAttackRange;
        meleeWeaponDamage = enemyData.meleeWeaponDamage;
        meleeTimePassed = meleeAttackCD; // Ready to attack immediately on spawn.

        hasRangedAttack = enemyData.hasRangedAttack;
        rangedAttackCD = enemyData.rangedAttackCD;
        rangedAttackRange = enemyData.rangedAttackRange;
        rangedWeaponDamage = enemyData.rangedWeaponDamage;
        projectileSpeed = enemyData.projectileSpeed;
        rangedTimePassed = rangedAttackCD; // Ready to attack immediately on spawn.

        aggroRange = enemyData.aggroRange;
        XPDrop = enemyData.XPDrop;

        agentChaseSpeed = enemyData.agentSpeed;
        agentPatrolSpeed = enemyData.patrolSpeed;

        EnemyDamageDealer[] allDealers = GetComponentsInChildren<EnemyDamageDealer>();
        foreach (EnemyDamageDealer dealer in allDealers)
        {
            dealer.Setup(meleeWeaponDamage);
        }

        healthBar.SetMaxHP((int)health);

        abilityController = GetComponent<AbilityController>();

        currentState = EnemyState.Patrolling;
        agent.speed = agentPatrolSpeed * _speedMultiplier;
        SetNewPatrolPoint();
    }

    public void ApplyWaveScaling(EnemyScaling scaling)
    {
        health *= scaling.healthMultiplier;
        healthBar.SetMaxHP((int)health);

        meleeWeaponDamage *= scaling.damageMultiplier;
        rangedWeaponDamage *= scaling.damageMultiplier;

        agentChaseSpeed *= scaling.speedMultiplier;
        agentPatrolSpeed *= scaling.speedMultiplier;
        agent.speed = agentPatrolSpeed * _speedMultiplier;

        XPDrop = Mathf.RoundToInt(XPDrop * scaling.xpMultiplier);

        EnemyDamageDealer[] allDealers = GetComponentsInChildren<EnemyDamageDealer>();
        foreach (EnemyDamageDealer dealer in allDealers)
        {
            dealer.Setup(meleeWeaponDamage);
        }
    }

    void Update()
    {
        if (isDying) return;

        animator.SetFloat("speed", agent.velocity.magnitude / agent.speed);
        if (player == null) return;

        // Tick attack cooldowns every frame (cheap arithmetic).
        meleeTimePassed += Time.deltaTime;
        rangedTimePassed += Time.deltaTime;
        if (_damageStaggerCooldown > 0f) _damageStaggerCooldown -= Time.deltaTime;

        float distanceToPlayer = Vector3.Distance(player.transform.position, transform.position);

        switch (currentState)
        {
            case EnemyState.Patrolling:
                if (distanceToPlayer <= aggroRange)
                {
                    Debug.Log($"[{name}][Patrolling] → Chasing: player spotted at {distanceToPlayer:F1}m (aggroRange={aggroRange:F1}m)");
                    if (aggroClip != null) AudioSource.PlayClipAtPoint(aggroClip, transform.position);
                    currentState = EnemyState.Chasing;
                }
                else
                {
                    agent.isStopped = false;
                    agent.speed = agentPatrolSpeed * _speedMultiplier;
                    agent.stoppingDistance = 2f;
                    HandlePatrollingAI();
                }
                break;

            case EnemyState.Chasing:
                if (distanceToPlayer <= aggroRange)
                {
                    // Throttle expensive evaluations (SphereCast + attack scoring).
                    aiEvalTimer += Time.deltaTime;
                    if (aiEvalTimer >= AIEvalInterval)
                    {
                        aiEvalTimer = 0f;

                        // Only run SphereCast for enemies that actually shoot.
                        if (hasRangedAttack)
                        {
                            hasLineOfSight = CheckLineOfSight();
                            if (hasLineOfSight)
                            {
                                lastSeenPosition = player.transform.position;
                            }
                        }
                        else
                        {
                            // Melee-only: track player position directly.
                            lastSeenPosition = player.transform.position;
                        }

                        cachedBestAttack = EvaluateBestAttack(distanceToPlayer);
                    }

                    agent.speed = agentChaseSpeed * _speedMultiplier;
                    HandleChasingAI(distanceToPlayer);
                }
                else
                {
                    // Player escaped aggro — transition to Searching
                    // if we have a recorded last-seen position.
                    isRepositioning = false;
                    repositionTimer = 0f;

                    if (lastSeenPosition != Vector3.zero)
                    {
                        Debug.Log($"[{name}][Chasing] → Searching: player left aggro range ({distanceToPlayer:F1}m). Heading to last seen position {lastSeenPosition}");
                        currentState = EnemyState.Searching;
                        searchTimer = 0f;
                        searchAttempts = 0;
                        agent.isStopped = false;
                        agent.speed = agentChaseSpeed * _speedMultiplier;
                        agent.stoppingDistance = 2f;
                        agent.SetDestination(lastSeenPosition);
                    }
                    else
                    {
                        Debug.Log($"[{name}][Chasing] → Patrolling: player left aggro range, no last-seen position recorded.");
                        currentState = EnemyState.Patrolling;
                    }
                }
                break;

            case EnemyState.Searching:
                agent.speed = agentChaseSpeed * _speedMultiplier;
                HandleSearchingAI(distanceToPlayer);
                break;
        }
    }


    private void HandlePatrollingAI()
    {
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            SetNewPatrolPoint();
        }
    }

    private void SetNewPatrolPoint()
    {
        Vector3 randomDirection = UnityEngine.Random.insideUnitSphere * patrolRadius;
        randomDirection += transform.position;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, patrolRadius, 1))
        {
            Debug.Log($"[{name}][Patrolling] New patrol point set: {hit.position}");
            agent.SetDestination(hit.position);
        }
    }


    private void HandleChasingAI(float distanceToPlayer)
    {
        transform.LookAt(player.transform);

        // 0. SPECIAL ABILITY (DashStep / FlashStep via AbilityController)
        if (abilityController != null &&
            distanceToPlayer <= enemyData.specialAbilityRange &&
            abilityController.IsReady(SpecialAbilitySlot))
        {
            Debug.Log($"[{name}][Chasing] Special ability fired at {distanceToPlayer:F1}m");
            abilityController.UseAbility(SpecialAbilitySlot, player);
        }

        // 1. EXECUTE BEST ATTACK — always highest priority, preempts repositioning.
        //    Attacks are scored by EvaluateBestAttack (throttled at AIEvalInterval).
        if (cachedBestAttack == AttackOption.Melee)
        {
            isRepositioning = false;
            repositionTimer = 0f;
            ExecuteMeleeAttack();
            return;
        }
        else if (cachedBestAttack == AttackOption.Ranged)
        {
            isRepositioning = false;
            repositionTimer = 0f;
            ExecuteRangedAttack();
            return;
        }

        // 2. REPOSITIONING — only evaluated when no attack is ready.
        if (isRepositioning)
        {
            repositionTimer += Time.deltaTime;

            bool arrivedAtStrafe = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance;
            bool timedOut = repositionTimer >= RepositionTimeout;

            if (arrivedAtStrafe || timedOut)
            {
                isRepositioning = false;
                repositionTimer = 0f;

                if (timedOut)
                {
                    Debug.Log($"[{name}][Chasing] Reposition timed out ({RepositionTimeout}s). " +
                              (hasMeleeAttack ? "Hybrid: pushing toward player." : "Resuming attack logic."));
                    if (hasMeleeAttack)
                    {
                        agent.isStopped = false;
                        agent.stoppingDistance = enemyData.stoppingDistance;
                        agent.SetDestination(player.transform.position);
                    }
                }
                else
                {
                    Debug.Log($"[{name}][Chasing] Reposition complete. Resuming attack logic.");
                }
            }
            else
            {
                return; // Still moving to strafe position.
            }
        }

        // 3. NO ATTACK READY + NOT REPOSITIONING — contextual movement fallback.
        HandleFallbackBehavior(distanceToPlayer);
    }


    private AttackOption EvaluateBestAttack(float distanceToPlayer)
    {
        AttackOption best = AttackOption.None;
        float bestDamage = 0f;

        // MELEE: available if in range and off cooldown.
        bool meleeReady = hasMeleeAttack
                       && distanceToPlayer <= meleeAttackRange
                       && meleeTimePassed >= meleeAttackCD;

        if (meleeReady && meleeWeaponDamage > bestDamage)
        {
            bestDamage = meleeWeaponDamage;
            best = AttackOption.Melee;
        }

        // RANGED: available if in range, off cooldown, AND has Line of Sight.
        bool rangedReady = hasRangedAttack
                        && distanceToPlayer <= rangedAttackRange
                        && rangedTimePassed >= rangedAttackCD
                        && hasLineOfSight;

        if (rangedReady && rangedWeaponDamage > bestDamage)
        {
            bestDamage = rangedWeaponDamage;
            best = AttackOption.Ranged;
        }

        return best;
    }

    private void ExecuteMeleeAttack()
    {
        Debug.Log($"[{name}][Chasing] Executing MELEE attack (dmg={meleeWeaponDamage})");
        agent.isStopped = false;
        agent.stoppingDistance = enemyData.stoppingDistance;
        agent.SetDestination(player.transform.position);
        animator.SetTrigger("attack");
        meleeTimePassed = 0f;
        cachedBestAttack = AttackOption.None; // Consumed — wait for next eval cycle.
    }

    private void ExecuteRangedAttack()
    {
        Debug.Log($"[{name}][Chasing] Executing RANGED attack (dmg={rangedWeaponDamage})");
        agent.isStopped = true;
        agent.stoppingDistance = enemyData.stoppingDistance;
        animator.SetTrigger("rangedAttack");
        rangedTimePassed = 0f;
        cachedBestAttack = AttackOption.None;
    }


    private void HandleFallbackBehavior(float distanceToPlayer)
    {
        // A) FLEE: Pure ranged enemy, player is dangerously close.
        if (!hasMeleeAttack && hasRangedAttack && distanceToPlayer < enemyData.fleeDistance)
        {
            Debug.Log($"[{name}][Chasing] Fallback A — FLEE: player too close ({distanceToPlayer:F1}m < fleeDistance={enemyData.fleeDistance:F1}m)");
            agent.isStopped = false;
            agent.stoppingDistance = 0.1f;
            Vector3 fleeDirection = (transform.position - player.transform.position).normalized;
            Vector3 fleeTarget = transform.position + fleeDirection * enemyData.fleeDistance;
            agent.SetDestination(fleeTarget);
        }
        // B) REPOSITION: Pure ranged only, in range, but no Line of Sight.
        //    Hybrids skip this and fall through to D (chase with melee instead).
        else if (hasRangedAttack && !hasMeleeAttack && distanceToPlayer <= rangedAttackRange && !hasLineOfSight)
        {
            Debug.Log($"[{name}][Chasing] Fallback B — REPOSITION: pure ranged, no LoS at {distanceToPlayer:F1}m");
            StartRepositioning();
        }
        // C) MAINTAIN DISTANCE: Pure ranged (no melee fallback), in range,
        //    has LoS, but ranged on cooldown.
        //
        //    BUG FIX #3: Only retreat if this is a PURE ranged enemy (!hasMeleeAttack).
        //    Hybrid enemies with melee should CHASE to engage in close combat instead.
        else if (hasRangedAttack && !hasMeleeAttack && distanceToPlayer <= rangedAttackRange && hasLineOfSight)
        {
            Debug.Log($"[{name}][Chasing] Fallback C — MAINTAIN DISTANCE: pure ranged on CD, holding at {distanceToPlayer:F1}m");
            MaintainDistance(distanceToPlayer, enemyData.stoppingDistance);
        }
        // D) CHASE: Has melee (hybrid or melee-only) — always push toward the player
        //    while ranged/melee cooldowns tick down.
        else if (hasMeleeAttack)
        {
            Debug.Log($"[{name}][Chasing] Fallback D — CHASE (melee/hybrid): closing in at {distanceToPlayer:F1}m");
            agent.isStopped = false;
            agent.stoppingDistance = enemyData.stoppingDistance;
            agent.SetDestination(player.transform.position);
        }
        // E) CHASE: Pure ranged, too far — close distance to get within firing range.
        else
        {
            Debug.Log($"[{name}][Chasing] Fallback E — CHASE (pure ranged, out of range): closing in at {distanceToPlayer:F1}m");
            agent.isStopped = false;
            agent.stoppingDistance = enemyData.stoppingDistance;
            agent.SetDestination(player.transform.position);
        }
    }



    private void StartRepositioning()
    {
        Debug.Log($"[{name}][Chasing] Starting reposition (strafe).");
        isRepositioning = true;
        repositionTimer = 0f;
        agent.isStopped = false;
        agent.stoppingDistance = 2;

        Vector3 strafe = (UnityEngine.Random.value > 0.5f) ? transform.right : -transform.right;
        Vector3 randomPoint = transform.position + (strafe * UnityEngine.Random.Range(5f, 10f));

        NavMeshHit fallbackHit;
        if (NavMesh.SamplePosition(randomPoint, out fallbackHit, 10f, NavMesh.AllAreas))
        {
            agent.SetDestination(fallbackHit.position);
        }
        else if (lastSeenPosition != Vector3.zero)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(lastSeenPosition, out hit, 2f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                return;
            }
        }
        else
        {
            agent.SetDestination(player.transform.position);
        }
    }

    private void MaintainDistance(float distanceToPlayer, float preferredDistance)
    {
        Debug.Log($"[{name}][Chasing] Maintaining distance — current={distanceToPlayer:F1}m, preferred={preferredDistance:F1}m");
        Vector3 retreatDirection = (transform.position - player.transform.position).normalized;
        Vector3 retreatTarget = transform.position + retreatDirection * (preferredDistance - distanceToPlayer);
        NavMeshHit hit;
        if (NavMesh.SamplePosition(retreatTarget, out hit, 2f, NavMesh.AllAreas))
        {
            agent.isStopped = false;
            agent.stoppingDistance = enemyData.stoppingDistance;
            agent.SetDestination(hit.position);
        }
    }

    private void HandleSearchingAI(float distanceToPlayer)
    {
        searchTimer += Time.deltaTime;

        // Player came back in range — re-engage immediately.
        if (distanceToPlayer <= aggroRange)
        {
            Debug.Log($"[{name}][Searching] → Chasing: player re-entered aggro range at {distanceToPlayer:F1}m");
            currentState = EnemyState.Chasing;
            return;
        }

        // Search timed out — give up.
        if (searchTimer >= SearchDuration)
        {
            Debug.Log($"[{name}][Searching] Search timed out after {SearchDuration}s. Giving up.");
            AbandonSearch();
            return;
        }

        // Arrived at current search waypoint — expand search.
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            searchAttempts++;

            if (searchAttempts >= MaxSearchAttempts)
            {
                Debug.Log($"[{name}][Searching] Max search attempts ({MaxSearchAttempts}) reached. Giving up.");
                AbandonSearch();
                return;
            }

            // Expanding radial search: each attempt checks further out.
            float searchRadius = searchAttempts * 5f;
            Debug.Log($"[{name}][Searching] Attempt {searchAttempts}/{MaxSearchAttempts} — expanding search radius to {searchRadius:F1}m");
            Vector3 searchOffset = UnityEngine.Random.insideUnitSphere * searchRadius;
            searchOffset.y = 0f; // Keep search on the ground plane.
            Vector3 searchPoint = lastSeenPosition + searchOffset;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(searchPoint, out hit, 10f, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
        }
    }


    private void AbandonSearch()
    {
        Debug.Log($"[{name}][Searching] → Patrolling: search abandoned, resuming patrol.");
        currentState = EnemyState.Patrolling;
        lastSeenPosition = Vector3.zero;
        aggroRange = enemyData.aggroRange; // Reset heightened alertness from TakeDamage.
        agent.stoppingDistance = 2f;
        SetNewPatrolPoint();
    }


    private bool CheckLineOfSight()
    {
        if (player == null || projectileSpawnPoint == null || enemyData == null)
        {
            return false;
        }

        Vector3 startPoint = projectileSpawnPoint.position;
        Vector3 targetPoint = player.transform.position + Vector3.up * 1f;
        Vector3 direction = (targetPoint - startPoint).normalized;
        float distance = Vector3.Distance(startPoint, targetPoint);
        float projectileRadius = enemyData.projectileRadius;


        DebugDrawLineOfSight(startPoint, direction, distance, projectileRadius);


        if (Physics.SphereCast(startPoint, projectileRadius, direction, out RaycastHit hit, distance, lineOfSightMask))
        {
            Debug.DrawLine(startPoint, hit.point, Color.red, 0.1f);
            return false;
        }

        return true;
    }

    private void DebugDrawLineOfSight(Vector3 start, Vector3 direction, float distance, float radius)
    {
        debug_LoS_Start = start;
        debug_LoS_Direction = direction;
        debug_LoS_Distance = distance;
        debug_LoS_Radius = radius;
        debug_LoS_Active = true;
    }


    public void SpawnProjectile()
    {
        if (isDying) return;

        if (enemyData.projectilePrefab == null) return;

        Vector3 aimTarget = player.transform.position + Vector3.up * 1f;
        Vector3 direction = (aimTarget - projectileSpawnPoint.position).normalized;
        Quaternion lookRotation = Quaternion.LookRotation(direction);

        GameObject blast = Instantiate(
            enemyData.projectilePrefab,
            projectileSpawnPoint.position,
            lookRotation
        );

        float damage = rangedWeaponDamage;
        float speed = projectileSpeed;

        Projectiles projectileScript = blast.GetComponent<Projectiles>();
        if (projectileScript != null)
        {
            projectileScript.Setup(damage, playerLayer, allColliders, speed);
        }
    }


    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            print(true);
            player = collision.gameObject;
        }
    }

    void Die()
    {
        if (isDying) return;
        isDying = true;
        if (deathClip != null) AudioSource.PlayClipAtPoint(deathClip, transform.position);

        Debug.Log($"[Enemy] {gameObject.name} died (XP drop: {XPDrop})");

        agent.enabled = false;
        if (GetComponent<Collider>() != null)
        {
            GetComponent<Collider>().enabled = false;
        }

        EnemyDamageDealer[] allDealers = GetComponentsInChildren<EnemyDamageDealer>();
        foreach (EnemyDamageDealer dealer in allDealers)
        {
            dealer.enabled = false;
        }

        StartCoroutine(DeathRoutine());
    }

    public void TakeDamage(float damageAmount)
    {
        if (isDying) return;

        float previousHealth = health;
        health -= damageAmount;
        healthBar.SetHP((int)health);
        if (_damageStaggerCooldown <= 0f)
        {
            animator.SetTrigger("damage");
            _damageStaggerCooldown = StaggerInterval;
            if (hurtClip != null) AudioSource.PlayClipAtPoint(hurtClip, transform.position);
        }
        ShowHealthBar();

        aggroRange = enemyData.aggroRange * 2f;

        Debug.Log($"[Enemy] {gameObject.name} took {damageAmount:F1} damage (Health: {previousHealth:F1} -> {health:F1})");

        if (health <= 0)
        {
            Die();
        }
    }

    public void ApplySlowdown(float duration, float slowAmount)
    {
        if (_slowCoroutine != null)
            StopCoroutine(_slowCoroutine);
        _slowCoroutine = StartCoroutine(SlowdownRoutine(duration, slowAmount));
    }

    private IEnumerator SlowdownRoutine(float duration, float slowAmount)
    {
        _speedMultiplier = 1f - Mathf.Clamp01(slowAmount);
        yield return new WaitForSeconds(duration);
        _speedMultiplier = 1f;
        _slowCoroutine = null;
    }

    private void ShowHealthBar()
    {
        healthBar.gameObject.SetActive(true);
    }

    public void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0) return;
        AudioSource.PlayClipAtPoint(footstepClips[UnityEngine.Random.Range(0, footstepClips.Length)], transform.position, 0.6f);
    }

    public void StartLeftHandDamage()
    {
        if (leftHandDealer != null)
            leftHandDealer.StartDealDamage();
    }

    public void EndLeftHandDamage()
    {
        if (leftHandDealer != null)
            leftHandDealer.EndDealDamage();
    }

    public void StartRightHandDamage()
    {
        if (rightHandDealer != null)
            rightHandDealer.StartDealDamage();
    }

    public void EndRightHandDamage()
    {
        if (rightHandDealer != null)
            rightHandDealer.EndDealDamage();
    }

    public void HitVFX(Vector3 hitPosition)
    {
        GameObject hit = Instantiate(hitVFX, hitPosition, Quaternion.identity);
    }


    private void OnDrawGizmos()
    {
        if (enemyData == null)
        {
            return;
        }

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, enemyData.meleeAttackRange);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, enemyData.aggroRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, enemyData.stoppingDistance);

        if (enemyData.hasRangedAttack)
        {
            Gizmos.color = Color.purple;
            Gizmos.DrawWireSphere(transform.position, enemyData.rangedAttackRange);
        }

        if (debug_LoS_Active)
        {
            Gizmos.color = Color.cyan;
            Vector3 currentDrawPoint = debug_LoS_Start;
            float step = 1.5f;
            for (float d = 0; d < debug_LoS_Distance; d += step)
            {
                currentDrawPoint = debug_LoS_Start + debug_LoS_Direction * d;
                Gizmos.DrawWireSphere(currentDrawPoint, debug_LoS_Radius);
            }
            Gizmos.DrawWireSphere(debug_LoS_Start + debug_LoS_Direction * debug_LoS_Distance, debug_LoS_Radius);
            Gizmos.DrawLine(debug_LoS_Start, debug_LoS_Start + debug_LoS_Direction * debug_LoS_Distance);

            debug_LoS_Active = false;
        }
    }


    private IEnumerator DeathRoutine()
    {
        float animationLength = GetAnimationClipLength();

        if (animationLength > 0)
        {
            animator.SetTrigger("death");
            yield return new WaitForSeconds(animationLength);
        }


        OnEnemyDied?.Invoke();

        GameObject ragdollInstance = Instantiate(ragdoll, transform.position, transform.rotation);

        // Apply a backward knockback impulse so the ragdoll falls onto its back.
        Vector3 knockbackDir = (-transform.forward + Vector3.up * 0.4f).normalized;
        foreach (Rigidbody rb in ragdollInstance.GetComponentsInChildren<Rigidbody>())
            rb.AddForce(knockbackDir * 15f, ForceMode.Impulse);

        // ShadowRagdoll manages its own lifetime (10 s auto-destroy, cancelled on first extraction attempt).
        ShadowRagdoll shadowRagdoll = ragdollInstance.AddComponent<ShadowRagdoll>();
        shadowRagdoll.Setup(enemyData, player);

        if (player != null)
        {
            player.GetComponent<PlayerStats>().AddXP(XPDrop);

            // Roll for ability loot drop — spawn a physical pickup card.
            if (enemyData.abilityDrop != null && UnityEngine.Random.value <= enemyData.dropChance)
            {
                PlayerAbilityInventory inv = player.GetComponent<PlayerAbilityInventory>();
                if (inv != null && !inv.OwnsAbility(enemyData.abilityDrop)
                    && GameManager.instance?.abilityCardPickupPrefab != null)
                {
                    Vector3 spawnPos = transform.position + Vector3.up * 0.5f;
                    GameObject card = Instantiate(GameManager.instance.abilityCardPickupPrefab, spawnPos, Quaternion.identity);
                    card.GetComponent<AbilityCardPickup>()?.Setup(enemyData.abilityDrop);
                    Debug.Log($"[Loot] {gameObject.name} dropped card: {enemyData.abilityDrop.abilityName}");
                }
            }
        }

        Destroy(this.gameObject);
    }

    private float GetAnimationClipLength()
    {
        if (string.IsNullOrEmpty(enemyData.deathAnimationName))
        {
            return 0.0f;
        }

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        foreach (AnimationClip clip in clips)
        {
            if (clip.name == enemyData.deathAnimationName)
            {
                return clip.length;
            }
        }

        Debug.LogWarning("Enemy '" + gameObject.name + "' specified death animation '" + enemyData.deathAnimationName + "' but it was not found in the Animator.");
        return 0.0f;
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.AI;


[CreateAssetMenu(fileName = "DashStepData", menuName = "Abilities/Dash Step")]
public class DashStepData : AbilityData
{
    [Header("Dash Settings")]
    [Tooltip("Distance in world units the caster lunges toward the target.")]
    public float dashDistance = 8f;

    [Tooltip("How long the dash takes in seconds. Lower = faster, more lightning-like.")]
    public float dashDuration = 0.15f;

    [Tooltip("NavMesh.SamplePosition search radius. Increase for uneven terrain.")]
    public float sampleRadius = 3f;

    [Header("Trail VFX")]
    [Tooltip("Instantiated and parented to the caster for the duration of the dash. " +
             "Use a particle trail or TrailRenderer for the lightning streak effect. " +
             "Automatically detached and faded out after the dash completes.")]
    public GameObject trailVfxPrefab;

    [Tooltip("Aura or wrap effect parented to the caster during the dash (e.g. lightning aura). " +
             "Detached and auto-destroyed once the dash finishes.")]
    public GameObject auraVfxPrefab;

    [Tooltip("Spawned at the arrival point. Falls back to vfxPrefab if left empty.")]
    public GameObject arrivalVfxPrefab;

    public override void Execute(GameObject caster, GameObject target)
    {
        if (target == null)
        {
            Debug.LogWarning($"[DashStepData] {caster.name}: target is null, dash aborted.");
            return;
        }

        NavMeshAgent agent = caster.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogWarning($"[DashStepData] {caster.name}: no NavMeshAgent found, dash aborted.");
            return;
        }

        Vector3 direction = (target.transform.position - caster.transform.position).normalized;
        Vector3 dashDestination = caster.transform.position + direction * dashDistance;

        NavMeshHit hit;
        if (!NavMesh.SamplePosition(dashDestination, out hit, sampleRadius, NavMesh.AllAreas))
        {
            Debug.LogWarning($"[DashStepData] {caster.name}: no valid NavMesh point near dash destination.");
            return;
        }

        // Departure VFX at the launch position (before movement starts).
        SpawnVFX(caster.transform.position, caster.transform.rotation);

        // AbilityController is guaranteed on any entity using the ability system.
        // Fall back to any MonoBehaviour if needed (e.g. player without AbilityController).
        MonoBehaviour host = caster.GetComponent<AbilityController>()
                          ?? caster.GetComponent<MonoBehaviour>();

        host.StartCoroutine(DashCoroutine(caster, agent, hit.position));
    }

    private IEnumerator DashCoroutine(GameObject caster, NavMeshAgent agent, Vector3 destination)
    {
        // Suspend NavMesh so we control position manually each frame.
        agent.isStopped = true;
        agent.updatePosition = false;
        agent.updateRotation = false;

        // Instantiate trail parented to the caster — it follows movement automatically.
        GameObject trail = null;
        if (trailVfxPrefab != null)
        {
            trail = Object.Instantiate(trailVfxPrefab, caster.transform.position, caster.transform.rotation);
            trail.transform.SetParent(caster.transform);
        }

        // Instantiate aura parented to the caster — wraps the entity during the dash.
        GameObject aura = null;
        if (auraVfxPrefab != null)
        {
            aura = Object.Instantiate(auraVfxPrefab, caster.transform.position, caster.transform.rotation);
            aura.transform.SetParent(caster.transform);
        }

        Vector3 startPos = caster.transform.position;
        float elapsed = 0f;

        while (elapsed < dashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dashDuration);

            // Ease-out: fast burst at start, soft stop at the destination.
            float easedT = 1f - Mathf.Pow(1f - t, 2f);
            caster.transform.position = Vector3.Lerp(startPos, destination, easedT);

            yield return null;
        }

        caster.transform.position = destination;

        // Detach trail so it stays in world space and fades out behind the caster.
        if (trail != null)
        {
            trail.transform.SetParent(null);

            ParticleSystem ps = trail.GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (trail.GetComponent<AutoDestroyVFX>() == null)
                    trail.AddComponent<AutoDestroyVFX>();
            }

            TrailRenderer tr = trail.GetComponentInChildren<TrailRenderer>();
            if (tr != null)
                tr.emitting = false;
        }

        // Detach aura and let it fade out.
        if (aura != null)
        {
            aura.transform.SetParent(null);

            ParticleSystem ps = aura.GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (aura.GetComponent<AutoDestroyVFX>() == null)
                    aura.AddComponent<AutoDestroyVFX>();
            }
        }

        // Arrival VFX at the landing spot.
        GameObject arrivalPrefab = arrivalVfxPrefab != null ? arrivalVfxPrefab : vfxPrefab;
        SpawnVFX(arrivalPrefab, destination, Quaternion.identity);

        // Restore full NavMesh control, syncing the agent's internal position to destination.
        agent.Warp(destination);
        agent.updatePosition = true;
        agent.updateRotation = true;
        agent.isStopped = false;
    }
}

using UnityEngine;
using UnityEngine.AI;


[CreateAssetMenu(fileName = "FlashStepData", menuName = "Abilities/Flash Step")]
public class FlashStepData : AbilityData
{
    [Header("Flash Settings")]
    [Tooltip("Radius of the circle around the target where the caster can land. " +
             "Smaller values place the caster close to (and flanking) the target.")]
    public float teleportRadius = 3f;

    [Tooltip("NavMesh.SamplePosition search radius. Increase if the terrain is uneven.")]
    public float sampleRadius = 3f;

    [Header("Landing VFX")]
    [Tooltip("Separate VFX to spawn at the arrival point (e.g. puff of smoke). " +
             "Must have a ParticleSystem component. Leave empty to reuse vfxPrefab.")]
    public GameObject landingVfxPrefab;

    public override void Execute(GameObject caster, GameObject target)
    {
        if (target == null)
        {
            Debug.LogWarning($"[FlashStepData] {caster.name} attempted a Flash Step but target is null.");
            return;
        }

        NavMeshAgent agent = caster.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogWarning($"[FlashStepData] {caster.name} has no NavMeshAgent. Flash Step aborted.");
            return;
        }

        // Capture departure position before warping.
        Vector3 departurePosition = caster.transform.position;

        // Pick a random point on the circumference of a circle around the target.
        // Using polar-to-Cartesian conversion for a uniform distribution.
        float randomAngle = Random.Range(0f, Mathf.PI * 2f);
        Vector3 offset = new Vector3(
            Mathf.Cos(randomAngle) * teleportRadius,
            0f,
            Mathf.Sin(randomAngle) * teleportRadius
        );
        Vector3 landingPoint = target.transform.position + offset;

        // Validate the landing spot is on the NavMesh before committing.
        NavMeshHit hit;
        if (NavMesh.SamplePosition(landingPoint, out hit, sampleRadius, NavMesh.AllAreas))
        {
            // Spawn departure VFX before warping.
            SpawnVFX(departurePosition, caster.transform.rotation);

            agent.Warp(hit.position);

            // Immediately face the target after blinking — critical for disorienting flanks.
            Vector3 lookDirection = (target.transform.position - caster.transform.position).normalized;
            if (lookDirection != Vector3.zero)
            {
                caster.transform.rotation = Quaternion.LookRotation(lookDirection);
            }

            // Spawn landing VFX — use landingVfxPrefab if assigned, else fall back to vfxPrefab.
            GameObject arrivalPrefab = landingVfxPrefab != null ? landingVfxPrefab : vfxPrefab;
            SpawnVFX(arrivalPrefab, hit.position, Quaternion.identity);
        }
        else
        {
            Debug.LogWarning($"[FlashStepData] No valid NavMesh position found near flash destination for {caster.name}.");
        }
    }
}

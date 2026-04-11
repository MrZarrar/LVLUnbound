using UnityEngine;
using UnityEngine.AI;


// Teleport ability - instantly moves the caster to a random point on a circle
// around the target (or around themselves if no target). Always snaps to the NavMesh.
[CreateAssetMenu(fileName = "FlashStepData", menuName = "Abilities/Flash Step")]
public class FlashStepData : AbilityData
{
    [Header("Flash Settings")]
    [Tooltip("Radius of the circle used for the teleport destination. " +
             "When targeting an enemy: lands this far from the target. " +
             "When self-cast (player, no target): teleports this far from the player in a random direction.")]
    public float teleportRadius = 3f;

    [Tooltip("NavMesh.SamplePosition search radius. Increase if the terrain is uneven.")]
    public float sampleRadius = 3f;

    [Header("Audio")]
    [Tooltip("Sound played at the departure point.")]
    public AudioClip teleportOutClip;
    [Tooltip("Sound played on arrival.")]
    public AudioClip teleportInClip;

    [Header("Landing VFX")]
    [Tooltip("Separate VFX to spawn at the arrival point (e.g. puff of smoke). " +
             "Must have a ParticleSystem component. Leave empty to reuse vfxPrefab.")]
    public GameObject landingVfxPrefab;

    public override void Execute(GameObject caster, GameObject target)
    {
        if (target != null)
            ExecuteTargeted(caster, target);
        else
            ExecuteSelf(caster);
    }


    private void ExecuteTargeted(GameObject caster, GameObject target)
    {
        NavMeshAgent agent = caster.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            return;
        }

        Vector3 departurePosition = caster.transform.position;
        Vector3 landingPoint = RandomCirclePoint(target.transform.position, teleportRadius);

        NavMeshHit hit;
        if (NavMesh.SamplePosition(landingPoint, out hit, sampleRadius, NavMesh.AllAreas))
        {
            if (teleportOutClip != null) AudioSource.PlayClipAtPoint(teleportOutClip, departurePosition);
            SpawnVFX(departurePosition, caster.transform.rotation);
            agent.Warp(hit.position);

            Vector3 lookDir = (target.transform.position - caster.transform.position).normalized;
            if (lookDir != Vector3.zero)
                caster.transform.rotation = Quaternion.LookRotation(lookDir);

            if (teleportInClip != null) AudioSource.PlayClipAtPoint(teleportInClip, hit.position);
            GameObject arrivalPrefab = landingVfxPrefab != null ? landingVfxPrefab : vfxPrefab;
            SpawnVFX(arrivalPrefab, hit.position, Quaternion.identity);

        }
    }


    private void ExecuteSelf(GameObject caster)
    {
        Vector3 landingPoint = RandomCirclePoint(caster.transform.position, teleportRadius);

        NavMeshHit hit;
        if (!NavMesh.SamplePosition(landingPoint, out hit, sampleRadius, NavMesh.AllAreas))
        {
            return;
        }

        Vector3 departurePosition = caster.transform.position;
        if (teleportOutClip != null) AudioSource.PlayClipAtPoint(teleportOutClip, departurePosition);
        SpawnVFX(departurePosition, caster.transform.rotation);

        // Disable CharacterController briefly so assignment to transform.position takes effect.
        CharacterController cc = caster.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        caster.transform.position = hit.position;
        if (cc != null) cc.enabled = true;

        NavMeshAgent agent = caster.GetComponent<NavMeshAgent>();
        if (agent != null) agent.Warp(hit.position);

        if (teleportInClip != null) AudioSource.PlayClipAtPoint(teleportInClip, hit.position);
        GameObject arrivalPrefab = landingVfxPrefab != null ? landingVfxPrefab : vfxPrefab;
        SpawnVFX(arrivalPrefab, hit.position, Quaternion.identity);

    }


    private Vector3 RandomCirclePoint(Vector3 center, float radius)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        return center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
    }
}

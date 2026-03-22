using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;


[CreateAssetMenu(fileName = "DashStepData", menuName = "Abilities/Dash Step")]
public class DashStepData : AbilityData
{
    [Header("Dash Settings")]
    [Tooltip("Distance in world units the player lunges toward their input direction.")]
    public float dashDistance = 8f;

    [Tooltip("How far in front of the target the agent lands (avoids clipping into the target).")]
    public float agentStandoffDistance = 1.5f;

    [Tooltip("How long the dash takes in seconds. Lower = faster, more lightning-like.")]
    public float dashDuration = 0.15f;

    [Tooltip("NavMesh.SamplePosition search radius. Increase for uneven terrain.")]
    public float sampleRadius = 3f;

    [Header("Audio")]
    [Tooltip("Sound played at the start of the dash.")]
    public AudioClip dashClip;
    [Tooltip("Sound played on dash arrival.")]
    public AudioClip arrivalClip;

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
        MonoBehaviour host = caster.GetComponent<AbilityController>()
                          ?? caster.GetComponent<MonoBehaviour>();

        CharacterController cc = caster.GetComponent<CharacterController>();
        if (cc != null)
        {
            // Direction = WASD input relative to camera; fall back to transform.forward.
            Vector3 dashDir = GetPlayerInputDirection(caster);
            Vector3 dashDestination = caster.transform.position + dashDir * dashDistance;

            NavMeshHit ccHit;
            if (!NavMesh.SamplePosition(dashDestination, out ccHit, sampleRadius, NavMesh.AllAreas))
            {
                // Try a shorter fallback dash if the full distance is off-mesh.
                dashDestination = caster.transform.position + dashDir * (dashDistance * 0.5f);
                if (!NavMesh.SamplePosition(dashDestination, out ccHit, sampleRadius, NavMesh.AllAreas))
                {
                    Debug.LogWarning($"[DashStepData] {caster.name}: no valid NavMesh point for player dash.");
                    return;
                }
            }

            SpawnVFX(caster.transform.position, caster.transform.rotation);
            host.StartCoroutine(PlayerDashCoroutine(caster, cc, ccHit.position));
            return;
        }

        if (target == null)
        {
            Debug.LogWarning($"[DashStepData] {caster.name}: target is null and no CharacterController found, dash aborted.");
            return;
        }

        NavMeshAgent agent = caster.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogWarning($"[DashStepData] {caster.name}: no NavMeshAgent or CharacterController found, dash aborted.");
            return;
        }

        // Agents teleport to just in front of the target so they never overshoot.
        Vector3 direction = (target.transform.position - caster.transform.position).normalized;
        Vector3 enemyDestination = target.transform.position - direction * agentStandoffDistance;

        NavMeshHit hit;
        if (!NavMesh.SamplePosition(enemyDestination, out hit, sampleRadius, NavMesh.AllAreas))
        {
            Debug.LogWarning($"[DashStepData] {caster.name}: no valid NavMesh point near enemy dash destination.");
            return;
        }

        SpawnVFX(caster.transform.position, caster.transform.rotation);
        host.StartCoroutine(DashCoroutine(caster, agent, hit.position));
    }

   

    private Vector3 GetPlayerInputDirection(GameObject caster)
    {
        PlayerInput playerInput = caster.GetComponent<PlayerInput>();
        if (playerInput != null)
        {
            InputAction moveAction = playerInput.actions["Move"];
            Vector2 input = moveAction.ReadValue<Vector2>();
            if (input.sqrMagnitude > 0.01f)
            {
                Transform cam = Camera.main != null ? Camera.main.transform : null;
                if (cam != null)
                {
                    Vector3 camForward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                    Vector3 camRight   = Vector3.ProjectOnPlane(cam.right,   Vector3.up).normalized;
                    return (camForward * input.y + camRight * input.x).normalized;
                }
                return new Vector3(input.x, 0f, input.y).normalized;
            }
        }
        return caster.transform.forward;
    }

    private IEnumerator PlayerDashCoroutine(GameObject caster, CharacterController cc, Vector3 destination)
    {
        // Disable the CharacterController so we can drive transform.position directly.
        cc.enabled = false;
        if (dashClip != null) AudioSource.PlayClipAtPoint(dashClip, caster.transform.position);

        GameObject trail = SpawnParentedVFX(trailVfxPrefab, caster);
        GameObject aura  = SpawnParentedVFX(auraVfxPrefab,  caster);

        Vector3 startPos = caster.transform.position;
        // Face dash direction.
        Vector3 dashDir = (destination - startPos);
        if (dashDir.sqrMagnitude > 0.001f)
            caster.transform.rotation = Quaternion.LookRotation(dashDir.normalized);

        float distance = Vector3.Distance(startPos, destination);
        Debug.Log($"[DashStep] {caster.name} (player) dashing from {startPos} to {destination} (distance: {distance:F1})");

        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dashDuration);
            float easedT = 1f - Mathf.Pow(1f - t, 2f);
            caster.transform.position = Vector3.Lerp(startPos, destination, easedT);
            yield return null;
        }

        caster.transform.position = destination;
        cc.enabled = true;

        DetachVFX(trail);
        DetachVFX(aura);
        if (arrivalClip != null) AudioSource.PlayClipAtPoint(arrivalClip, destination);

        GameObject arrivalPrefab = arrivalVfxPrefab != null ? arrivalVfxPrefab : vfxPrefab;
        SpawnVFX(arrivalPrefab, destination, Quaternion.identity);
    }

   

    private IEnumerator DashCoroutine(GameObject caster, NavMeshAgent agent, Vector3 destination)
    {
        agent.isStopped = true;
        agent.updatePosition = false;
        agent.updateRotation = false;

        GameObject trail = SpawnParentedVFX(trailVfxPrefab, caster);
        GameObject aura  = SpawnParentedVFX(auraVfxPrefab,  caster);

        Vector3 startPos = caster.transform.position;
        if (dashClip != null) AudioSource.PlayClipAtPoint(dashClip, startPos);
        float distance = Vector3.Distance(startPos, destination);
        Debug.Log($"[DashStep] {caster.name} (enemy) dashing from {startPos} to {destination} (distance: {distance:F1})");

        float elapsed = 0f;

        while (elapsed < dashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dashDuration);
            float easedT = 1f - Mathf.Pow(1f - t, 2f);
            caster.transform.position = Vector3.Lerp(startPos, destination, easedT);
            yield return null;
        }

        caster.transform.position = destination;

        DetachVFX(trail);
        DetachVFX(aura);
        if (arrivalClip != null) AudioSource.PlayClipAtPoint(arrivalClip, destination);

        GameObject arrivalPrefab = arrivalVfxPrefab != null ? arrivalVfxPrefab : vfxPrefab;
        SpawnVFX(arrivalPrefab, destination, Quaternion.identity);

        agent.Warp(destination);
        agent.updatePosition = true;
        agent.updateRotation = true;
        agent.isStopped = false;
    }

   
    private GameObject SpawnParentedVFX(GameObject prefab, GameObject parent)
    {
        if (prefab == null) return null;
        GameObject instance = Object.Instantiate(prefab, parent.transform.position, parent.transform.rotation);
        instance.transform.SetParent(parent.transform);
        return instance;
    }

    private void DetachVFX(GameObject vfxObject)
    {
        if (vfxObject == null) return;
        vfxObject.transform.SetParent(null);

        ParticleSystem ps = vfxObject.GetComponentInChildren<ParticleSystem>();
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (vfxObject.GetComponent<AutoDestroyVFX>() == null)
                vfxObject.AddComponent<AutoDestroyVFX>();
        }

        TrailRenderer tr = vfxObject.GetComponentInChildren<TrailRenderer>();
        if (tr != null)
            tr.emitting = false;
    }
}

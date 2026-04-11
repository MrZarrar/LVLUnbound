using UnityEngine;

// Destroys the GameObject once its ParticleSystem has fully played out.
// Added automatically by AbilityData.SpawnVFX() to any one-shot VFX that lacks it.
[RequireComponent(typeof(ParticleSystem))]
public class AutoDestroyVFX : MonoBehaviour
{
    private ParticleSystem ps;

    void Start()
    {
        ps = GetComponent<ParticleSystem>();
    }

    void Update()
    {
        if (ps != null && !ps.IsAlive())
        {
            Destroy(gameObject);
        }
    }
}
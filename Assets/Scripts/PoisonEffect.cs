using System.Collections;
using UnityEngine;


// DoT component added to enemies on hit when the player has an active PoisonBuff.
// Damage ticks every 0.5s for the configured duration, then self-destructs.
// Re-applying while active resets the duration and DPS.
public class PoisonEffect : MonoBehaviour
{
    private const float TickInterval = 0.5f;

    private float _dps;
    private float _remainingDuration;
    private Coroutine _dotCoroutine;

    public void Apply(float damagePerSecond, float duration)
    {
        _dps = damagePerSecond;
        _remainingDuration = duration;

        if (_dotCoroutine == null)
            _dotCoroutine = StartCoroutine(DoTRoutine());
    }

    private IEnumerator DoTRoutine()
    {
        Enemy enemy = GetComponent<Enemy>();

        while (_remainingDuration > 0f)
        {
            yield return new WaitForSeconds(TickInterval);
            _remainingDuration -= TickInterval;

            float tickDamage = _dps * TickInterval;
            if (enemy != null)
            {
                enemy.TakeDamage(tickDamage);
            }
        }

        _dotCoroutine = null;
        Destroy(this);
    }
}

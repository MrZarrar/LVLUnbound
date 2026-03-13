using System.Collections;
using UnityEngine;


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

        Debug.Log($"[Poison] Poison effect applied to {gameObject.name} ({_dps} DPS for {duration}s)");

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
                Debug.Log($"[Poison] {gameObject.name} took {tickDamage:F1} poison damage (remaining duration: {_remainingDuration:F2}s)");
            }
        }

        Debug.Log($"[Poison] Poison effect ended on {gameObject.name}");
        _dotCoroutine = null;
        Destroy(this);
    }
}

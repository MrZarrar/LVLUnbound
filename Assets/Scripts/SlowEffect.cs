using System.Collections;
using UnityEngine;

public class SlowEffect : MonoBehaviour
{
    private float _remainingDuration;
    private Coroutine _trackCoroutine;


    public void Apply(float slowAmount, float duration)
    {
        _remainingDuration = duration;

        // Always re-apply so Enemy.ApplySlowdown restarts its own timer.
        Enemy enemy = GetComponent<Enemy>();
        if (enemy == null)
        {
            Destroy(this);
            return;
        }

        enemy.ApplySlowdown(duration, slowAmount);

        if (_trackCoroutine == null)
            _trackCoroutine = StartCoroutine(TrackDuration());
    }

    private IEnumerator TrackDuration()
    {
        while (_remainingDuration > 0f)
        {
            yield return null;
            _remainingDuration -= Time.deltaTime;
        }

        _trackCoroutine = null;
        Destroy(this);
    }
}

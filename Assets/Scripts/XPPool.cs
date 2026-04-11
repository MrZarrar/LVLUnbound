using System.Collections;
using UnityEngine;

// Debug/easter egg XP source for testing higher-level dungeons.
// First contact bursts the player to targetLevel; subsequent contacts give
// continuous XP per second while standing in the trigger.
public class XPPool : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int targetLevel = 16;
    [SerializeField] private int continuousXPPerSecond = 50;

    private int _timesEntered = 0;
    private bool _playerInside = false;
    private PlayerStats _playerStats;
    private Coroutine _activeCoroutine;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        _playerStats = other.GetComponentInParent<PlayerStats>();
        if (_playerStats == null)
            _playerStats = other.GetComponent<PlayerStats>();
        if (_playerStats == null) return;

        _timesEntered++;

        if (_timesEntered == 1)
        {
            _activeCoroutine = StartCoroutine(GiveXPToTargetLevel(_playerStats, targetLevel));
        }
        else
        {
            _playerInside = true;
            _activeCoroutine = StartCoroutine(ContinuousXP());
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        _playerInside = false;

        if (_activeCoroutine != null)
        {
            StopCoroutine(_activeCoroutine);
            _activeCoroutine = null;
        }
    }

    // Gives XP one level at a time so each LevelUp() is properly triggered
    private IEnumerator GiveXPToTargetLevel(PlayerStats stats, int target)
    {
        while (stats.level < target)
        {
            int needed = stats.xpToNextLevel - stats.currentXP;
            stats.AddXP(needed);
            yield return null; 
        }
    }

    private IEnumerator ContinuousXP()
    {
        while (_playerInside)
        {
            yield return new WaitForSeconds(1f);
            if (_playerStats != null)
                _playerStats.AddXP(continuousXPPerSecond);
        }
    }
}

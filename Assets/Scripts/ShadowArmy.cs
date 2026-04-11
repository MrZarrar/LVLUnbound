using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Manages the player's shadow extraction and summoning system.
// Shadows drained from killed enemies are stored as ShadowRecords (reserve)
// then spawned as ShadowEnemy instances (active). Active shadows cost mana per second.
public class ShadowArmy : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioClip summonClip;
    [SerializeField] private AudioClip releaseClip;

    [Header("VFX")]
    public GameObject summonVfxPrefab;
    public GameObject releasePuffPrefab;
    public GameObject shadowAuraPrefab;

    [Header("Shadow Extraction")]
    public GameObject arisePromptPrefab;

    [Tooltip("All enemy types that can be shadow extracted. Used for save/load name lookup.")]
    [SerializeField] private EnemyData[] enemyRegistry;

    [Header("Summon Settings")]
    public float summonRadius = 3f;

    public List<ShadowRecord> reserveShadows = new List<ShadowRecord>();

    public List<ShadowEnemy> activeShadows = new List<ShadowEnemy>();

    public event Action OnArmyChanged;

    private HealthSystem _healthSystem;
    private Animator _animator;

    void Awake()
    {
        _healthSystem = GetComponent<HealthSystem>();
        _animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (_healthSystem == null || activeShadows.Count == 0) return;
        for (int i = activeShadows.Count - 1; i >= 0; i--)
        {
            if (activeShadows[i] == null) { activeShadows.RemoveAt(i); continue; }
            if (!_healthSystem.TryUseMana(activeShadows[i].ManaPerSecond * Time.deltaTime))
                ReleaseShadow(activeShadows[i]);
        }
    }

    public void AddShadow(EnemyData enemyData)
    {
        ShadowRecord existing = reserveShadows.Find(r => r.enemyData == enemyData);
        if (existing != null)
            existing.count++;
        else
            reserveShadows.Add(new ShadowRecord { enemyData = enemyData, count = 1 });

        OnArmyChanged?.Invoke();
    }

    public void SummonShadows(ShadowRecord record, int count)
    {
        if (record == null || record.enemyData == null || record.enemyData.enemyPrefab == null) return;

        _animator?.SetTrigger("summon");
        if (summonClip != null) AudioSource.PlayClipAtPoint(summonClip, transform.position);
        int toSummon = Mathf.Min(count, record.count);
        for (int i = 0; i < toSummon; i++)
        {
            Vector3 spawnPos = GetSpawnPosition();

            if (summonVfxPrefab != null)
                Instantiate(summonVfxPrefab, spawnPos, Quaternion.identity);

            GameObject instance = Instantiate(record.enemyData.enemyPrefab, spawnPos, Quaternion.identity);
            instance.tag = "Shadow";

            Enemy enemyComp = instance.GetComponent<Enemy>();
            if (enemyComp != null) enemyComp.enabled = false;

            if (shadowAuraPrefab != null)
            {
                GameObject aura = Instantiate(shadowAuraPrefab, instance.transform);
                aura.transform.localPosition = Vector3.zero;
                aura.transform.localRotation = Quaternion.identity;
            }

            ShadowEnemy se = instance.AddComponent<ShadowEnemy>();
            se.Setup(record.enemyData, this, record.enemyData.shadowManaPerSecond);
            activeShadows.Add(se);

            record.count--;
        }

        if (record.count <= 0)
            reserveShadows.Remove(record);

        OnArmyChanged?.Invoke();
    }

    public void ReleaseShadow(ShadowEnemy shadow)
    {
        if (shadow == null || !activeShadows.Contains(shadow)) return;
        activeShadows.Remove(shadow);
        if (releaseClip != null) AudioSource.PlayClipAtPoint(releaseClip, shadow.transform.position);

        SpawnReleasePuff(shadow.transform.position);

        AddShadow(shadow.EnemyData);  // fires OnArmyChanged

        Destroy(shadow.gameObject);
    }

    public void OnShadowKilled(ShadowEnemy shadow)
    {
        activeShadows.Remove(shadow);
        SpawnReleasePuff(shadow.transform.position);
        OnArmyChanged?.Invoke();
    }


    private Vector3 GetSpawnPosition()
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector2 circle = UnityEngine.Random.insideUnitCircle * summonRadius;
            Vector3 candidate = transform.position + new Vector3(circle.x, 0f, circle.y);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(candidate, out hit, 3f, NavMesh.AllAreas))
                return hit.position;
        }
        return transform.position; // fallback
    }

    private void SpawnReleasePuff(Vector3 position)
    {
        if (releasePuffPrefab != null)
            Instantiate(releasePuffPrefab, position, Quaternion.identity);
    }

    private int GetReserveCount(EnemyData data)
    {
        ShadowRecord r = reserveShadows.Find(x => x.enemyData == data);
        return r != null ? r.count : 0;
    }

    public ShadowArmySaveData SaveArmy()
    {
        // Remove destroyed references first
        for (int i = activeShadows.Count - 1; i >= 0; i--)
            if (activeShadows[i] == null) activeShadows.RemoveAt(i);

        // Merge reserve + active shadows by enemy name
        var merged = new System.Collections.Generic.Dictionary<string, int>();
        foreach (ShadowRecord r in reserveShadows)
            if (r.enemyData != null)
                merged[r.enemyData.name] = r.count;
        foreach (ShadowEnemy se in activeShadows)
        {
            if (se == null || se.EnemyData == null) continue;
            string key = se.EnemyData.name;
            merged[key] = merged.ContainsKey(key) ? merged[key] + 1 : 1;
        }

        ShadowArmySaveData data = new ShadowArmySaveData();
        foreach (var kvp in merged)
        {
            data.reserveShadowNames.Add(kvp.Key);
            data.reserveShadowCounts.Add(kvp.Value);
        }
        return data;
    }

    public void ResetToDefaults()
    {
        for (int i = activeShadows.Count - 1; i >= 0; i--)
            if (activeShadows[i] != null) Destroy(activeShadows[i].gameObject);
        activeShadows.Clear();
        reserveShadows.Clear();
        OnArmyChanged?.Invoke();
    }

    public void LoadArmy(ShadowArmySaveData data)
    {
        if (data == null || enemyRegistry == null) return;

        reserveShadows.Clear();

        for (int i = 0; i < data.reserveShadowNames.Count && i < data.reserveShadowCounts.Count; i++)
        {
            EnemyData found = FindEnemyInRegistry(data.reserveShadowNames[i]);
            if (found != null)
                reserveShadows.Add(new ShadowRecord { enemyData = found, count = data.reserveShadowCounts[i] });
        }

        OnArmyChanged?.Invoke();
    }

    private EnemyData FindEnemyInRegistry(string enemyName)
    {
        if (enemyRegistry == null) return null;
        foreach (EnemyData e in enemyRegistry)
            if (e != null && e.name == enemyName) return e;
        return null;
    }
}

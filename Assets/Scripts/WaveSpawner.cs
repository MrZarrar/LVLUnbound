using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;

public class WaveSpawner : MonoBehaviour
{
    [Header("Wave Config")]
    [SerializeField] private Wave[] waves;
    [SerializeField] private Transform[] spawnPoints;

    [Header("Adaptive Config (optional - overrides static waves)")]
    [SerializeField] private AdaptiveWaveConfig adaptiveConfig;

    [SerializeField] private GameObject exitPortalPrefab;
    [SerializeField] private Transform exitPortalSpawnPoint;
    [SerializeField] private float portalSpawnHeightOffset = 2f;

    [Header("Audio")]
    [SerializeField] private AudioClip waveStartClip;
    [SerializeField] private AudioClip bossSpawnClip;
    [SerializeField] private AudioClip bossDefeatedClip;
    [SerializeField] private AudioClip enemySpawnClip;

    [Header("Boss Config")]
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private Transform bossSpawnPoint;

    [Header("Boss Minion Config")]
    [SerializeField] private GameObject minionPrefab;
    [SerializeField] private int minionCount = 4;
    [SerializeField] private float minionSpawnInterval = 3f;



    [SerializeField] private float announcementDuration = 2.5f;

    private TextMeshProUGUI enemiesLeftText;
    private TextMeshProUGUI waveCounterText;
    private TextMeshProUGUI waveAnnouncementText;

    private int currentWaveIndex = 0;
    private int enemiesLeftInWave;
    private bool bossHasSpawned = false;

    private void OnEnable()
    {
        Enemy.OnEnemyDied += HandleEnemyDied;
    }

    private void OnDisable()
    {
        Enemy.OnEnemyDied -= HandleEnemyDied;

        if (GameManager.instance != null)
        {
            if (enemiesLeftText != null)
            {
                enemiesLeftText.text = ""; 
                enemiesLeftText.gameObject.SetActive(false); 
            }
            if (waveCounterText != null)
            {
                waveCounterText.text = ""; 
                waveCounterText.gameObject.SetActive(false); 
            }
            
            if (waveAnnouncementText != null)
            {
                waveAnnouncementText.gameObject.SetActive(false);
            }
        }
    }

    void Start()
    {

        if (GameManager.instance != null)
        {
            enemiesLeftText = GameManager.instance.enemiesLeftText;
            waveCounterText = GameManager.instance.waveCounterText;
            waveAnnouncementText = GameManager.instance.waveAnnouncementText;
        }
        else
        {
            Debug.LogError("WaveSpawner could not find GameManager! UI will not work.");

            return;
        }

        if (enemiesLeftText != null)
        {
            enemiesLeftText.gameObject.SetActive(true);
        }
        if (waveCounterText != null)
        {
            waveCounterText.gameObject.SetActive(true);
        }

    }

    public void BeginSpawning()
    {
        StartWave(currentWaveIndex);
    }

    void StartWave(int waveIndex)
    {
        int totalWaves = adaptiveConfig != null ? adaptiveConfig.waveTiers.Length : waves.Length;

        if (waveIndex >= totalWaves)
        {
            if (!bossHasSpawned && bossPrefab != null)
            {
                SpawnBoss();
            }
            else if (bossHasSpawned)
            {
                Debug.Log("All waves and boss cleared!");
            }
            return;
        }

        AudioManager.Instance?.PlaySFX(waveStartClip);
        StartCoroutine(ShowWaveAnnouncement("Wave " + (currentWaveIndex + 1)));

        if (adaptiveConfig != null)
        {
            AdaptiveWaveTier tier = adaptiveConfig.waveTiers[waveIndex];
            enemiesLeftInWave = tier.spawnCount;

            PlayerStats stats = PlayerPersistence.instance.GetComponent<PlayerStats>();
            BuildProfile profile = BuildProfile.FromPlayer(stats);
            List<EnemyData> composedEnemies = WaveComposer.ComposeWave(profile, adaptiveConfig, waveIndex);

            LogWaveComposition(profile, composedEnemies);

            UpdateUI();
            StartCoroutine(SpawnAdaptiveWaveRoutine(composedEnemies, tier.timeBetweenSpawns, tier.scaling));
        }
        else
        {
            Wave currentWave = waves[waveIndex];
            enemiesLeftInWave = currentWave.spawnCount;

            UpdateUI();
            StartCoroutine(SpawnWaveRoutine(currentWave));
        }
    }

    IEnumerator SpawnWaveRoutine(Wave wave)
    {
        for (int i = 0; i < wave.spawnCount; i++)
        {
            EnemyData enemyData = wave.enemiesToSpawn[Random.Range(0, wave.enemiesToSpawn.Length)];
            Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

            Instantiate(enemyData.enemyPrefab, spawnPoint.position, spawnPoint.rotation);
            if (enemySpawnClip != null) AudioSource.PlayClipAtPoint(enemySpawnClip, spawnPoint.position);

            yield return new WaitForSeconds(wave.timeBetweenSpawns);
        }
    }

    IEnumerator SpawnAdaptiveWaveRoutine(List<EnemyData> enemies, float timeBetweenSpawns, EnemyScaling scaling)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

            GameObject spawned = Instantiate(enemies[i].enemyPrefab, spawnPoint.position, spawnPoint.rotation);

            Enemy enemy = spawned.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.ApplyWaveScaling(scaling);
            }

            if (enemySpawnClip != null) AudioSource.PlayClipAtPoint(enemySpawnClip, spawnPoint.position);

            yield return new WaitForSeconds(timeBetweenSpawns);
        }
    }

    private void LogWaveComposition(BuildProfile profile, List<EnemyData> enemies)
    {
        string buildInfo = $"Build: STR={profile.StrengthWeight:F2} AGI={profile.AgilityWeight:F2} INT={profile.IntelligenceWeight:F2} VIT={profile.VitalityWeight:F2}";
        string flags = "";
        if (profile.IsMeleeFocused) flags += "Melee ";
        if (profile.IsCasterFocused) flags += "Caster ";
        if (profile.IsAgilityFocused) flags += "Agility ";
        if (profile.IsTankFocused) flags += "Tank ";
        if (profile.IsBalanced) flags += "Balanced";

        string enemyNames = string.Join(", ", enemies.Select(e => e.name));
        Debug.Log($"[AdaptiveWave] {buildInfo} [{flags.Trim()}] | Spawning: {enemyNames}");
    }

    void SpawnBoss()
    {
        Debug.Log("Spawning BOSS!");
        bossHasSpawned = true;
        AudioManager.Instance?.PlaySFX(bossSpawnClip);
        AudioManager.Instance?.PlayBossMusic();

        enemiesLeftInWave = 1;

        Transform spawnPoint = bossSpawnPoint != null ? bossSpawnPoint : spawnPoints[Random.Range(0, spawnPoints.Length)];
        Instantiate(bossPrefab, spawnPoint.position, spawnPoint.rotation);

        StartCoroutine(ShowWaveAnnouncement("!! BOSS FIGHT !!"));

        if (minionPrefab != null && minionCount > 0)
        {
            enemiesLeftInWave += minionCount;

            StartCoroutine(SpawnMinionsRoutine());
        }

        UpdateUIForBossWave();
    }

    private IEnumerator ShowWaveAnnouncement(string message)
    {
        waveAnnouncementText.text = message;
        waveAnnouncementText.gameObject.SetActive(true);

        yield return new WaitForSeconds(announcementDuration);

        waveAnnouncementText.gameObject.SetActive(false);
    }


    IEnumerator SpawnMinionsRoutine()
    {
        for (int i = 0; i < minionCount; i++)
        {
            yield return new WaitForSeconds(minionSpawnInterval);

            Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
            Instantiate(minionPrefab, spawnPoint.position, spawnPoint.rotation);
            Debug.Log("Spawning minion!");
        }
    }


    void HandleEnemyDied()
    {
        enemiesLeftInWave--; 

        if (enemiesLeftInWave <= 0)
        {
            if (bossHasSpawned)
            {
                Debug.Log("BOSS DEFEATED! YOU WIN!");
                AudioManager.Instance?.PlaySFX(bossDefeatedClip);

                // Show win message
                StartCoroutine(ShowWaveAnnouncement("!! BOSS DEFEATED !!"));
                enemiesLeftText.text = "YOU WIN!";
                waveCounterText.text = "";
                
                SpawnExitPortal(); 
            }
            else
            {

                currentWaveIndex++;
                StartWave(currentWaveIndex);
            }
        }
        else
        {

            if (bossHasSpawned)
            {
                UpdateUIForBossWave(); 
            }
            else
            {
                UpdateUI();
            }
        }
    }

    void UpdateUI()
    {
        if (bossHasSpawned) return;

        enemiesLeftText.text = $"Enemies Left: {enemiesLeftInWave}";

        int totalWaves = adaptiveConfig != null ? adaptiveConfig.waveTiers.Length : waves.Length;
        int wavesLeft = totalWaves - currentWaveIndex;

        if (wavesLeft > 0)
        {
            waveCounterText.text = $"Waves until Boss: {wavesLeft}";
        }
        else
        {
            waveCounterText.text = "Next wave is the BOSS!";
        }


    }
    void UpdateUIForBossWave()
    {
        enemiesLeftText.text = $"Enemies Left: {enemiesLeftInWave}";
        waveCounterText.text = "!! BOSS WAVE !!";
    }
    
    private void SpawnExitPortal()
    {
        if (exitPortalPrefab == null) return;
        
        Transform spawnPoint = exitPortalSpawnPoint != null ? exitPortalSpawnPoint : bossSpawnPoint;

        Vector3 spawnPosition = spawnPoint.position + (Vector3.up * portalSpawnHeightOffset);
        
        Instantiate(exitPortalPrefab, spawnPosition, Quaternion.identity);
    }
}
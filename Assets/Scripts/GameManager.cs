using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    [Header("UI References")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Button restartButton;

    [SerializeField] private GameObject loadingPanel;

    [SerializeField] private float gameOverDelay = 5f;

    [SerializeField] private TextMeshProUGUI dungeonTitleText;
    [SerializeField] private float dungeonIntroDuration = 3f;
    [SerializeField] private GameObject statsPanel;
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private GameObject shadowArmyPanel;
    [SerializeField] private TextMeshProUGUI inventoryKeybindText;

    [Header("Audio")]
    [SerializeField] private AudioClip menuOpenClip;
    [SerializeField] private AudioClip menuCloseClip;
    [SerializeField] private AudioClip buttonClickClip;

    [Header("Loot")]
    public GameObject abilityCardPickupPrefab;
    public GameObject weaponPickupPrefab;

    public TextMeshProUGUI enemiesLeftText;
    public TextMeshProUGUI waveCounterText;
    public TextMeshProUGUI waveAnnouncementText;
    private Portal.SpawnTargetType spawnType;
    private string targetPortalID;
    private string targetSpawnPointID;

    private PlayerStatData savedStats;

    private bool isStatsMenuOpen = false;
    private bool isInventoryOpen = false;
    private bool isShadowArmyOpen = false;
    public bool IsAnyMenuOpen => isStatsMenuOpen || isInventoryOpen || isShadowArmyOpen;
    private PlayerInput playerInput;



    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        gameOverPanel.SetActive(false);
        Time.timeScale = 1f;

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(RestartGame);
        }

        RegisterButtonSounds();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (enemiesLeftText != null) enemiesLeftText.text = "";
        if (waveCounterText != null) waveCounterText.text = "";
        if (waveAnnouncementText != null) waveAnnouncementText.gameObject.SetActive(false);
        
        if(dungeonTitleText != null) dungeonTitleText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (playerInput == null && PlayerPersistence.instance != null)
        {
            playerInput = PlayerPersistence.instance.GetComponent<PlayerInput>();
        }

        if (playerInput != null && playerInput.actions["ToggleStats"].triggered)
            ToggleStatsMenu();

        if (playerInput != null && playerInput.actions["ToggleInventory"].triggered)
            ToggleInventoryMenu();
    }


    public void ToggleStatsMenu()
    {
        isStatsMenuOpen = !isStatsMenuOpen;

        if (isStatsMenuOpen)
        {
            isInventoryOpen = false;
            isShadowArmyOpen = false;
            if (inventoryPanel != null)  inventoryPanel.SetActive(false);
            if (shadowArmyPanel != null) shadowArmyPanel.SetActive(false);
        }

        if (statsPanel != null)
        {
            statsPanel.SetActive(isStatsMenuOpen);

            if (isStatsMenuOpen && PlayerPersistence.instance != null)
                PlayerPersistence.instance.GetComponent<PlayerStats>().UpdateStatUI();
        }

        AudioManager.Instance?.PlaySFX(isStatsMenuOpen ? menuOpenClip : menuCloseClip);
        UpdateCursorState();
    }

    public void ToggleInventoryMenu()
    {
        isInventoryOpen = !isInventoryOpen;

        if (isInventoryOpen)
        {
            isStatsMenuOpen = false;
            isShadowArmyOpen = false;
            if (statsPanel != null)     statsPanel.SetActive(false);
            if (shadowArmyPanel != null) shadowArmyPanel.SetActive(false);
        }

        if (inventoryPanel != null)
            inventoryPanel.SetActive(isInventoryOpen);

        if (isInventoryOpen && inventoryKeybindText != null)
            inventoryKeybindText.color = Color.white;

        AudioManager.Instance?.PlaySFX(isInventoryOpen ? menuOpenClip : menuCloseClip);
        UpdateCursorState();
    }

    public void ToggleShadowArmyMenu()
    {
        isShadowArmyOpen = !isShadowArmyOpen;

        if (isShadowArmyOpen)
        {
            isStatsMenuOpen = false;
            isInventoryOpen = false;
            if (statsPanel != null)     statsPanel.SetActive(false);
            if (inventoryPanel != null) inventoryPanel.SetActive(false);
        }

        if (shadowArmyPanel != null)
            shadowArmyPanel.SetActive(isShadowArmyOpen);

        AudioManager.Instance?.PlaySFX(isShadowArmyOpen ? menuOpenClip : menuCloseClip);
        UpdateCursorState();
    }

    private void UpdateCursorState()
    {
        bool anyMenuOpen = isStatsMenuOpen || isInventoryOpen || isShadowArmyOpen;
        Cursor.visible = anyMenuOpen;
        Cursor.lockState = anyMenuOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private void OnEnable()
    {
        HealthSystem.OnPlayerDied += HandlePlayerDeath;
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayerAbilityInventory.OnNewAbilityAcquired += OnNewAbilityAcquired;
    }

    private void OnDisable()
    {
        HealthSystem.OnPlayerDied -= HandlePlayerDeath;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerAbilityInventory.OnNewAbilityAcquired -= OnNewAbilityAcquired;
    }

    private void OnNewAbilityAcquired()
    {
        if (inventoryKeybindText != null)
            inventoryKeybindText.color = Color.green;
    }

    private void HandlePlayerDeath()
    {
        StartCoroutine(ShowGameOverScreenRoutine());
    }

    private IEnumerator ShowGameOverScreenRoutine()
    {

        yield return new WaitForSeconds(gameOverDelay);

        Camera overviewCamera = GameObject.FindWithTag("OverviewCamera")?.GetComponent<Camera>();

        if (overviewCamera != null)
        {
            overviewCamera.enabled = true;
        }
        else
        {
            Debug.LogWarning("GameManager: No 'OverviewCamera' found. Can't switch camera on death.");
        }


        AudioManager.Instance?.PlayGameOverStinger();
        gameOverPanel.SetActive(true);

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void StoreSavedStats(PlayerStatData data)
    {
        savedStats = data;
    }

    public void RestartGame()
    {

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
        
        StartCoroutine(LoadSceneRoutine(SceneManager.GetActiveScene().name));
        
    }

    public void LoadScene(string sceneName, Portal.SpawnTargetType type, string portalID, string spawnID)
    {
        this.spawnType = type;
        this.targetPortalID = portalID;
        this.targetSpawnPointID = spawnID;
        
        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        Time.timeScale = 1f;
        if(loadingPanel != null) loadingPanel.SetActive(true);

        float startTime = Time.time; 

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);

        while (!asyncLoad.isDone)
        {

            if (asyncLoad.progress >= 0.9f)
            {
                if (Time.time - startTime >= 3.0f)
                {
                    asyncLoad.allowSceneActivation = true;
                }
            }
            yield return null; 
        }
    }


    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (PlayerPersistence.instance != null)
        {
            GameObject player = PlayerPersistence.instance.gameObject;

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = true;
            
            Character character = player.GetComponent<Character>();
            if (character != null) character.enabled = true;

            HealthSystem health = player.GetComponent<HealthSystem>();
            if (health != null && health.playerSkin != null)
            {
                health.playerSkin.SetActive(true);
            }

            Transform spawnPoint = FindSpawnPoint();
            
            if (spawnPoint != null)
            {
                if (controller != null) controller.enabled = false;
                player.transform.position = spawnPoint.position;
                player.transform.rotation = spawnPoint.rotation;
                if (controller != null) controller.enabled = true;
            }
            
            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            if (scene.name == "Village") 
            {
                playerStats.SaveStats(this);
            }
            else if (savedStats != null) 
            {
                playerStats.LoadStats(savedStats);
                health.FullHeal();
            }
        }
        
        if (spawnType == Portal.SpawnTargetType.PortalID && !string.IsNullOrEmpty(targetPortalID))
        {
            Portal[] portals = FindObjectsByType<Portal>(FindObjectsSortMode.None);
            foreach (Portal portal in portals)
            {
                if (portal.portalID == targetPortalID)
                {
                    portal.StartCooldown(10f);
                    break;
                }
            }
        }

        targetPortalID = null;
        targetSpawnPointID = null;
        
        if(loadingPanel != null) loadingPanel.SetActive(false);

        RegisterButtonSounds();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        if (scene.name != "Village")
        {
            StartCoroutine(DungeonIntroSequence());
        }
    }
    
    private IEnumerator DungeonIntroSequence()
    {
        // Find the cameras
        GameObject playerCamObject = PlayerPersistence.instance.GetComponentInChildren<Camera>().gameObject;
        Camera overviewCamera = GameObject.FindWithTag("OverviewCamera")?.GetComponent<Camera>();

        // Switch cameras
        if (playerCamObject != null) playerCamObject.SetActive(false);
        if (overviewCamera != null) overviewCamera.enabled = true;
        if (dungeonTitleText != null) dungeonTitleText.gameObject.SetActive(true);

        // Wait
        yield return new WaitForSeconds(dungeonIntroDuration);

        // Switch cameras back
        if (dungeonTitleText != null) dungeonTitleText.gameObject.SetActive(false);
        if (overviewCamera != null) overviewCamera.enabled = false;
        if (playerCamObject != null) playerCamObject.SetActive(true);
        
        WaveSpawner spawner = FindAnyObjectByType<WaveSpawner>();
        if (spawner != null)
        {
            spawner.BeginSpawning();
        }
        else
        {
            Debug.LogError("Dungeon Intro finished, but no WaveSpawner was found!");
        }
    }

    private void RegisterButtonSounds()
    {
        if (buttonClickClip == null) return;
        foreach (Button btn in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            btn.onClick.AddListener(() => AudioManager.Instance?.PlaySFX(buttonClickClip));
    }

    private Transform FindSpawnPoint()
    {
        if (spawnType == Portal.SpawnTargetType.PortalID && !string.IsNullOrEmpty(targetPortalID))
        {
            Portal[] portals = FindObjectsByType<Portal>(FindObjectsSortMode.None);
            foreach (Portal portal in portals)
            {
                if (portal.portalID == targetPortalID)
                {
                    return portal.transform;
                }
            }
            Debug.LogWarning("Portal target '" + targetPortalID + "' not found! Spawning at 0,0,0.");
        }
        else if (spawnType == Portal.SpawnTargetType.SpawnPointID && !string.IsNullOrEmpty(targetSpawnPointID))
        {
            SpawnPoint[] spawners = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
            foreach (SpawnPoint spawn in spawners)
            {
                if (spawn.spawnPointID == targetSpawnPointID)
                {
                    return spawn.transform;
                }
            }
            Debug.LogWarning("SpawnPoint target '" + targetSpawnPointID + "' not found! Spawning at 0,0,0.");
        }

        Debug.LogError("No valid spawn point found! Spawning at world origin (0, 0, 0).");
        return null;
    }
}
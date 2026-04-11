using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.InputSystem;

// Singleton that persists across scenes and coordinates high-level game flow:
// scene loading, menu toggling, dialogue, game-over, and player save/restore.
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

    [Header("Pause")]
    [SerializeField] private GameObject pausePanel;

    [Header("Dialogue")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI dialogueBodyText;
    [SerializeField] private TextMeshProUGUI dialogueChoicesText;

    public static event System.Action<DialogueNode> OnNodeShown;
    public static event System.Action OnDialogueClosed;

    private DialogueNode[] _dialogueTree;
    private int _currentNodeIndex;
    public bool IsDialogueOpen => dialoguePanel != null && dialoguePanel.activeSelf;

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

    private MasterSaveData savedDungeonEntry;
    public bool pendingNewGame;
    private bool isRestartingDungeon;

    public MasterSaveData pendingSaveLoad;

    private bool isStatsMenuOpen  = false;
    private bool isInventoryOpen  = false;
    private bool isShadowArmyOpen = false;
    private bool _isPaused        = false;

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
            return;
        }

        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 1;

#if UNITY_WEBGL || UNITY_EDITOR || UNITY_STANDALONE_OSX
        QualitySettings.SetQualityLevel(0, true); // Mobile tier
#endif

        QualitySettings.shadowDistance = 25f;
        QualitySettings.shadowCascades = 2;
    }

    void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel    != null) pausePanel.SetActive(false);
        Time.timeScale = 1f;

        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);

        RegisterButtonSounds();

        string startScene = SceneManager.GetActiveScene().name;
        if (startScene == "MainMenu")
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
        }

        if (enemiesLeftText     != null) enemiesLeftText.text = "";
        if (waveCounterText     != null) waveCounterText.text = "";
        if (waveAnnouncementText != null) waveAnnouncementText.gameObject.SetActive(false);
        if (dungeonTitleText    != null) dungeonTitleText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (playerInput == null && PlayerPersistence.instance != null)
            playerInput = PlayerPersistence.instance.GetComponent<PlayerInput>();

        if (IsDialogueOpen)
        {
            DialogueNode node = _dialogueTree[_currentNodeIndex];
            int maxChoice = (node.choices != null && node.choices.Length > 0) ? node.choices.Length : 1;
            for (int i = 0; i < maxChoice && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    if (node.choices == null || node.choices.Length == 0) { CloseDialogue(); return; }
                    int next = node.choices[i].nextNodeIndex;
                    if (next < 0) CloseDialogue();
                    else ShowNode(next);
                    return;
                }
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsAnyMenuOpen)
                CloseAllMenus();
            else if (!IsVillageOrMenuScene())
                TogglePause();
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
            isInventoryOpen  = false;
            isShadowArmyOpen = false;
            if (inventoryPanel  != null) inventoryPanel.SetActive(false);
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
            isStatsMenuOpen  = false;
            isShadowArmyOpen = false;
            if (statsPanel      != null) statsPanel.SetActive(false);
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
            if (statsPanel     != null) statsPanel.SetActive(false);
            if (inventoryPanel != null) inventoryPanel.SetActive(false);
        }

        if (shadowArmyPanel != null)
            shadowArmyPanel.SetActive(isShadowArmyOpen);

        AudioManager.Instance?.PlaySFX(isShadowArmyOpen ? menuOpenClip : menuCloseClip);
        UpdateCursorState();
    }

    private void CloseAllMenus()
    {
        if (isStatsMenuOpen)       ToggleStatsMenu();
        else if (isInventoryOpen)  ToggleInventoryMenu();
        else if (isShadowArmyOpen) ToggleShadowArmyMenu();
    }

    private void UpdateCursorState()
    {
        bool anyMenuOpen = isStatsMenuOpen || isInventoryOpen || isShadowArmyOpen;
        Cursor.visible   = anyMenuOpen;
        Cursor.lockState = anyMenuOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    public void TogglePause()
    {
        HealthSystem health = PlayerPersistence.instance?.GetComponent<HealthSystem>();
        if (health != null && health.IsDead) return;

        _isPaused = !_isPaused;
        Time.timeScale = _isPaused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(_isPaused);
        Cursor.visible   = _isPaused;
        Cursor.lockState = _isPaused ? CursorLockMode.None : CursorLockMode.Locked;
    }

    public void ResumeGame()
    {
        if (_isPaused) TogglePause();
    }

    public void ShowDialogue(DialogueNode[] tree)
    {
        if (tree == null || tree.Length == 0) return;
        _dialogueTree = tree;
        ShowNode(0);
    }

    private void ShowNode(int index)
    {
        if (index < 0 || index >= _dialogueTree.Length) { CloseDialogue(); return; }
        _currentNodeIndex = index;
        DialogueNode node = _dialogueTree[index];
        dialoguePanel.SetActive(true);
        dialogueBodyText.text = node.text;
        OnNodeShown?.Invoke(node);

        if (node.choices == null || node.choices.Length == 0)
        {
            dialogueChoicesText.text = "[Press 1 to close]";
            return;
        }

        string choiceDisplay = "";
        for (int i = 0; i < node.choices.Length; i++)
            choiceDisplay += $"{i + 1}. {node.choices[i].text}\n";
        dialogueChoicesText.text = choiceDisplay.TrimEnd();
    }

    public void CloseDialogue()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        OnDialogueClosed?.Invoke();
        _dialogueTree = null;
        UpdateCursorState();
    }

    private bool IsVillageOrMenuScene()
    {
        return SceneManager.GetActiveScene().name == "MainMenu";
    }

    public void ReturnToMainMenu()
    {
        _isPaused      = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void OnEnable()
    {
        HealthSystem.OnPlayerDied += HandlePlayerDeath;
        SceneManager.sceneLoaded  += OnSceneLoaded;
        PlayerAbilityInventory.OnNewAbilityAcquired += OnNewAbilityAcquired;
    }

    private void OnDisable()
    {
        HealthSystem.OnPlayerDied -= HandlePlayerDeath;
        SceneManager.sceneLoaded  -= OnSceneLoaded;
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
            overviewCamera.enabled = true;

        AudioManager.Instance?.PlayGameOverStinger();
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    private MasterSaveData BuildSnapshot(GameObject player)
    {
        MasterSaveData data = new MasterSaveData();
        data.lastScene = SceneManager.GetActiveScene().name;

        PlayerStats stats = player.GetComponent<PlayerStats>();
        if (stats != null) data.statData = stats.GetStatData();

        HealthSystem health = player.GetComponent<HealthSystem>();
        if (health != null) data.vitals = health.GetVitalsSaveData();

        PlayerAbilityInventory abi = player.GetComponent<PlayerAbilityInventory>();
        if (abi != null) data.inventoryData = abi.SaveInventory();

        PlayerWeaponInventory wepInv = player.GetComponent<PlayerWeaponInventory>();
        if (wepInv != null) data.weaponData = wepInv.SaveWeaponInventory();

        ShadowArmy shadows = player.GetComponent<ShadowArmy>();
        if (shadows != null) data.shadowData = shadows.SaveArmy();

        return data;
    }

    private void TrySaveGame(GameObject player)
    {
        MasterSaveData data = BuildSnapshot(player);
        data.lastScene = "Village";
        SaveManager.Save(data);
    }

    private void ResetPlayerToDefaults(GameObject player)
    {
        PlayerStats stats = player.GetComponent<PlayerStats>();
        if (stats != null)
        {
            PlayerStatData defaults = new PlayerStatData
            {
                level = 1, currentXP = 0, xpToNextLevel = 100,
                strength = 10, agility = 10, intelligence = 10, vitality = 10,
                unspentPoints = 0
            };
            stats.LoadStats(defaults);
        }
        player.GetComponent<PlayerWeaponInventory>()?.ResetToDefaults();
        player.GetComponent<PlayerAbilityInventory>()?.ResetToDefaults();
        player.GetComponent<ShadowArmy>()?.ResetToDefaults();
    }

    private void ApplySaveData(MasterSaveData data, GameObject player)
    {
        PlayerStats stats = player.GetComponent<PlayerStats>();
        if (stats != null && data.statData != null)
        {
            stats.LoadStats(data.statData);
        }

        HealthSystem health = player.GetComponent<HealthSystem>();
        if (health != null) health.FullHeal();

        PlayerAbilityInventory abi = player.GetComponent<PlayerAbilityInventory>();
        if (abi != null && data.inventoryData != null) abi.LoadInventory(data.inventoryData);

        PlayerWeaponInventory wepInv = player.GetComponent<PlayerWeaponInventory>();
        if (wepInv != null && data.weaponData != null) wepInv.LoadWeaponInventory(data.weaponData);

        ShadowArmy shadows = player.GetComponent<ShadowArmy>();
        if (shadows != null && data.shadowData != null) shadows.LoadArmy(data.shadowData);
    }

    public void RestartGame()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel    != null) pausePanel.SetActive(false);
        isRestartingDungeon = true;
        StartCoroutine(LoadSceneRoutine(SceneManager.GetActiveScene().name));
    }

    public void LoadScene(string sceneName)
    {
        spawnType          = default;
        targetPortalID     = null;
        targetSpawnPointID = null;
        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    public void LoadScene(string sceneName, Portal.SpawnTargetType type, string portalID, string spawnID)
    {
        spawnType          = type;
        targetPortalID     = portalID;
        targetSpawnPointID = spawnID;
        // Snapshot FULL player state before entering dungeon; also write to disk to preserve
        // pre-dungeon progress across browser sessions (itch.io / WebGL).
        if (PlayerPersistence.instance != null)
        {
            savedDungeonEntry = BuildSnapshot(PlayerPersistence.instance.gameObject);
            SaveManager.Save(savedDungeonEntry);
        }
        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        _isPaused      = false;
        Time.timeScale = 1f;
        if (loadingPanel != null) loadingPanel.SetActive(true);

        float startTime = Time.time;
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);

        // Unity holds async loads at 0.9 progress until allowSceneActivation is set.
        // We enforce a minimum 3-second loading screen so it does not flash by.
        while (!asyncLoad.isDone)
        {
            if (asyncLoad.progress >= 0.9f && Time.time - startTime >= 3.0f)
                asyncLoad.allowSceneActivation = true;
            yield return null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
        {
            if (loadingPanel != null) loadingPanel.SetActive(false);
            if (pausePanel   != null) pausePanel.SetActive(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
            RegisterButtonSounds();
            return;
        }

        if (PlayerPersistence.instance != null)
        {
            GameObject player = PlayerPersistence.instance.gameObject;

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = true;

            Character character = player.GetComponent<Character>();
            if (character != null) character.enabled = true;

            HealthSystem health = player.GetComponent<HealthSystem>();
            if (health != null && health.playerSkin != null)
                health.playerSkin.SetActive(true);

            Transform spawnPoint = FindSpawnPoint();
            if (spawnPoint != null)
            {
                if (controller != null) controller.enabled = false;
                player.transform.position = spawnPoint.position;
                player.transform.rotation = spawnPoint.rotation;
                if (controller != null) controller.enabled = true;
            }

            if (scene.name == "Village")
            {
                if (pendingSaveLoad != null)
                {
                    ApplySaveData(pendingSaveLoad, player);
                    pendingSaveLoad = null;
                }
                else if (SaveManager.PendingLoad)
                {
                    MasterSaveData saved = SaveManager.Load();
                    if (saved != null) ApplySaveData(saved, player);
                    SaveManager.PendingLoad = false;
                }
                else if (pendingNewGame)
                {
                    pendingNewGame = false;
                    ResetPlayerToDefaults(player);
                    TrySaveGame(player);
                }
                else
                {
                    TrySaveGame(player);
                }
            }
            else if (savedDungeonEntry != null)
            {
                if (isRestartingDungeon)
                    ApplySaveData(savedDungeonEntry, player);  // reset everything to pre-dungeon state
                else
                    health?.FullHeal();  // fresh dungeon entry: weapons/abilities already correct in memory
                isRestartingDungeon = false;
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

        targetPortalID     = null;
        targetSpawnPointID = null;

        if (loadingPanel != null) loadingPanel.SetActive(false);

        RegisterButtonSounds();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;

        if (scene.name != "Village")
            StartCoroutine(DungeonIntroSequence());
    }

    private IEnumerator DungeonIntroSequence()
    {
        GameObject playerCamObject = PlayerPersistence.instance.GetComponentInChildren<Camera>().gameObject;
        Camera overviewCamera = GameObject.FindWithTag("OverviewCamera")?.GetComponent<Camera>();

        if (playerCamObject != null)  playerCamObject.SetActive(false);
        if (overviewCamera  != null)  overviewCamera.enabled = true;
        if (dungeonTitleText != null)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            dungeonTitleText.text = sceneName switch
            {
                "Shadowcrypt Castle" => "Shadowcrypt Castle",
                "Inferno"            => "Inferno",
                "Training"           => "Training Grounds",
                _                    => sceneName
            };
            dungeonTitleText.gameObject.SetActive(true);
        }

        yield return new WaitForSeconds(dungeonIntroDuration);

        if (dungeonTitleText != null) dungeonTitleText.gameObject.SetActive(false);
        if (overviewCamera  != null)  overviewCamera.enabled = false;
        if (playerCamObject != null)  playerCamObject.SetActive(true);

        WaveSpawner spawner = FindAnyObjectByType<WaveSpawner>();
        if (spawner != null)
            spawner.BeginSpawning();
        else
            Debug.LogError("Dungeon Intro finished, but no WaveSpawner was found!");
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
                    return portal.transform;
            }
        }
        else if (spawnType == Portal.SpawnTargetType.SpawnPointID && !string.IsNullOrEmpty(targetSpawnPointID))
        {
            SpawnPoint[] spawners = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
            foreach (SpawnPoint spawn in spawners)
            {
                if (spawn.spawnPointID == targetSpawnPointID)
                    return spawn.transform;
            }
        }

        SpawnPoint fallback = FindAnyObjectByType<SpawnPoint>();
        if (fallback != null) return fallback.transform;

        Debug.LogError("No valid spawn point found! Spawning at world origin.");
        return null;
    }
}

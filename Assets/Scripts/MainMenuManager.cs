using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("How To Play")]
    [SerializeField] private GameObject howToPlayPanel;

    [Header("Loading")]
    [SerializeField] private GameObject loadingPanel;

    [Header("Settings Panel")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    void Start()
    {
        // Continue is only available when a save exists
        if (continueButton != null)
            continueButton.interactable = SaveManager.HasSave();

        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);

        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        LoadVolumeSettings();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    public void OnNewGame()
    {
        SaveManager.DeleteSave();
        if (GameManager.instance != null)
            GameManager.instance.pendingNewGame = true;
        StartCoroutine(LoadSceneAsync("Village"));
    }

    public void OnContinue()
    {
        if (!SaveManager.HasSave()) return;
        SaveManager.PendingLoad = true;
        StartCoroutine(LoadSceneAsync("Village"));
    }

    private IEnumerator LoadSceneAsync(string sceneName)
    {
        if (loadingPanel    != null) loadingPanel.SetActive(true);
        if (howToPlayPanel  != null) howToPlayPanel.SetActive(false);

        if (newGameButton  != null) newGameButton.interactable  = false;
        if (continueButton != null) continueButton.interactable = false;
        if (settingsButton != null) settingsButton.interactable = false;
        if (quitButton     != null) quitButton.interactable     = false;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone)
            yield return null;
    }

    public void OnQuit()
    {
#if !UNITY_WEBGL
        Application.Quit();
#endif
    }

    public void ToggleHowToPlay()
    {
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(!howToPlayPanel.activeSelf);
    }

    public void ToggleSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(!settingsPanel.activeSelf);
    }

    public void OnMusicVolumeChanged(float value)
    {
        SaveManager.SetMusicVolume(value);
        AudioManager.Instance?.SetMusicVolume(value);
    }

    public void OnSFXVolumeChanged(float value)
    {
        SaveManager.SetSFXVolume(value);
        AudioManager.Instance?.SetSFXVolume(value);
    }

    private void LoadVolumeSettings()
    {
        float music = SaveManager.GetMusicVolume();
        float sfx   = SaveManager.GetSFXVolume();

        if (musicVolumeSlider != null) musicVolumeSlider.value = music;
        if (sfxVolumeSlider   != null) sfxVolumeSlider.value   = sfx;

        AudioManager.Instance?.SetMusicVolume(music);
        AudioManager.Instance?.SetSFXVolume(sfx);
    }
}

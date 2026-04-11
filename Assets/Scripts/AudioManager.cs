using UnityEngine;
using UnityEngine.SceneManagement;

// Singleton audio controller that persists across scenes.
// Handles BGM (one track per scene), ambient, and SFX sources separately
// so volume can be tuned independently.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambientSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Scene BGM")]
    [SerializeField] private AudioClip mainMenuBGM;
    [SerializeField] private AudioClip villageBGM;
    [SerializeField] private AudioClip infernoBGM;
    [SerializeField] private AudioClip castleBGM;
    [SerializeField] private AudioClip bossBGM;
    [SerializeField] private AudioClip gameOverStinger;

    [Header("Player Combat")]
    [SerializeField] private AudioClip swordSwingClip;
    [SerializeField] private AudioClip swordHitClip;
    [SerializeField] private AudioClip swordDrawClip;
    [SerializeField] private AudioClip swordSheathClip;

    [Header("Music Settings")]
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.2f;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (musicSource != null)
        {
            musicSource.loop = true;
            musicSource.volume = musicVolume;
        }
        if (ambientSource != null)
        {
            ambientSource.loop = true;
            ambientSource.volume = musicVolume * 0.5f;
        }
        if (sfxSource != null)
        {
            sfxSource.loop = false;
            sfxSource.volume = sfxVolume;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlaySceneMusic(scene.name);
    }


    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, volume * sfxVolume);
    }

    public void PlayMusic(AudioClip clip, float volume = -1f)
    {
        if (clip == null || musicSource == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;

        float vol = volume < 0f ? musicVolume : volume;
        musicSource.clip = clip;
        musicSource.volume = vol;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null)
            musicSource.Stop();
    }

    public void PlayBossMusic()
    {
        PlayMusic(bossBGM);
    }

    public void PlayGameOverStinger()
    {
        StopMusic();
        PlaySFX(gameOverStinger);
    }

    public void PlaySwordSwing(Vector3 pos)  => AudioSource.PlayClipAtPoint(swordSwingClip, pos);
    public void PlaySwordHit(Vector3 pos)    => AudioSource.PlayClipAtPoint(swordHitClip, pos);
    public void PlaySwordDraw(Vector3 pos)   => AudioSource.PlayClipAtPoint(swordDrawClip, pos);
    public void PlaySwordSheath(Vector3 pos) => AudioSource.PlayClipAtPoint(swordSheathClip, pos);

    public void PlaySceneMusic(string sceneName)
    {
        switch (sceneName)
        {
            case "MainMenu":
                PlayMusic(mainMenuBGM);
                break;
            case "Village":
                PlayMusic(villageBGM);
                break;
            case "Inferno":
                PlayMusic(infernoBGM);
                break;
            case "Shadowcrypt Castle":
                PlayMusic(castleBGM);
                break;
            default:
                PlayMusic(infernoBGM);
                break;
        }
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (musicSource  != null) musicSource.volume  = musicVolume;
        if (ambientSource != null) ambientSource.volume = musicVolume * 0.5f;
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        if (sfxSource != null) sfxSource.volume = sfxVolume;
    }

    public float GetMusicVolume() => musicVolume;
    public float GetSFXVolume()   => sfxVolume;
}

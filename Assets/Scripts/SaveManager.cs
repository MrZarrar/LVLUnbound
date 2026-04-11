using UnityEngine;

// Thin static wrapper around PlayerPrefs for JSON save/load.
// Using PlayerPrefs instead of file I/O keeps the save system compatible
// with the WebGL (itch.io) build where the filesystem is sandboxed.
public static class SaveManager
{
    private const string SAVE_KEY      = "LevelUnbound_Save";
    private const string MUSIC_VOL_KEY = "LevelUnbound_MusicVol";
    private const string SFX_VOL_KEY   = "LevelUnbound_SFXVol";

    public static bool HasSave() => PlayerPrefs.HasKey(SAVE_KEY);

    public static void Save(MasterSaveData data)
    {
        PlayerPrefs.SetString(SAVE_KEY, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static MasterSaveData Load()
    {
        if (!HasSave()) return null;
        return JsonUtility.FromJson<MasterSaveData>(PlayerPrefs.GetString(SAVE_KEY));
    }

    public static void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SAVE_KEY);
        PlayerPrefs.Save();
    }

    public static bool PendingLoad { get; set; }

    public static void SetMusicVolume(float v)
    {
        PlayerPrefs.SetFloat(MUSIC_VOL_KEY, Mathf.Clamp01(v));
    }

    public static void SetSFXVolume(float v)
    {
        PlayerPrefs.SetFloat(SFX_VOL_KEY, Mathf.Clamp01(v));
    }

    public static float GetMusicVolume() => PlayerPrefs.GetFloat(MUSIC_VOL_KEY, 0.2f);
    public static float GetSFXVolume()   => PlayerPrefs.GetFloat(SFX_VOL_KEY,   1f);
}

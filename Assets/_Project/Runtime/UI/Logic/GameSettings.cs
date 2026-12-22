using System;
using UnityEngine;

/// <summary>
/// Player settings (volume, look sensitivity, invert Y, display), stored in PlayerPrefs under
/// "settings.&lt;name&gt;". Values are clamped on load and on set, so a hand-edited PlayerPrefs
/// entry can never push the game outside the supported range.
/// </summary>
public static class GameSettings
{
    public const float DefaultMasterVolume = 0.8f;
    public const float DefaultMusicVolume = 0.7f;
    public const float DefaultSensitivity = 1f;
    public const float MinSensitivity = 0.25f;
    public const float MaxSensitivity = 3f;
    public const int CurrentResolution = -1;

    private const string DefaultPrefix = "settings.";
    private const string MasterVolumeKey = "masterVolume";
    private const string MusicVolumeKey = "musicVolume";
    private const string SensitivityKey = "sensitivity";
    private const string InvertYKey = "invertY";
    private const string FullscreenKey = "fullscreen";
    private const string ResolutionKey = "resolutionIndex";

    private static string storageKeyPrefix = DefaultPrefix;
    private static bool loaded;
    private static float masterVolume = DefaultMasterVolume;
    private static float musicVolume = DefaultMusicVolume;
    private static float sensitivity = DefaultSensitivity;
    private static bool invertY;
    private static bool fullscreen = true;
    private static int resolutionIndex = CurrentResolution;

    /// <summary>Raised after any value changes, and after Load or ResetToDefaults.</summary>
    public static event Action Changed;

    /// <summary>The PlayerPrefs key prefix. Tests point it at a scratch prefix.</summary>
    public static string StorageKeyPrefix
    {
        get { return storageKeyPrefix; }
        set
        {
            storageKeyPrefix = string.IsNullOrEmpty(value) ? DefaultPrefix : value;
            loaded = false;
        }
    }

    public static float MasterVolume
    {
        get { EnsureLoaded(); return masterVolume; }
        set { EnsureLoaded(); masterVolume = ClampVolume(value); Notify(); }
    }

    public static float MusicVolume
    {
        get { EnsureLoaded(); return musicVolume; }
        set { EnsureLoaded(); musicVolume = ClampVolume(value); Notify(); }
    }

    public static float Sensitivity
    {
        get { EnsureLoaded(); return sensitivity; }
        set { EnsureLoaded(); sensitivity = ClampSensitivity(value); Notify(); }
    }

    public static bool InvertY
    {
        get { EnsureLoaded(); return invertY; }
        set { EnsureLoaded(); invertY = value; Notify(); }
    }

    public static bool Fullscreen
    {
        get { EnsureLoaded(); return fullscreen; }
        set { EnsureLoaded(); fullscreen = value; Notify(); }
    }

    /// <summary>Index into DisplayOptions.Sizes, or -1 for "keep the current resolution".</summary>
    public static int ResolutionIndex
    {
        get { EnsureLoaded(); return resolutionIndex; }
        set { EnsureLoaded(); resolutionIndex = Math.Max(CurrentResolution, value); Notify(); }
    }

    /// <summary>True once the player has saved display settings at least once.</summary>
    public static bool HasSavedDisplay
    {
        get { return PlayerPrefs.HasKey(Key(FullscreenKey)); }
    }

    public static float ClampVolume(float value)
    {
        return float.IsNaN(value) ? 0f : Mathf.Clamp01(value);
    }

    public static float ClampSensitivity(float value)
    {
        if (float.IsNaN(value))
        {
            return DefaultSensitivity;
        }
        return Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
    }

    public static void Load()
    {
        masterVolume = ClampVolume(PlayerPrefs.GetFloat(Key(MasterVolumeKey), DefaultMasterVolume));
        musicVolume = ClampVolume(PlayerPrefs.GetFloat(Key(MusicVolumeKey), DefaultMusicVolume));
        sensitivity = ClampSensitivity(PlayerPrefs.GetFloat(Key(SensitivityKey), DefaultSensitivity));
        invertY = PlayerPrefs.GetInt(Key(InvertYKey), 0) != 0;
        fullscreen = PlayerPrefs.GetInt(Key(FullscreenKey), Screen.fullScreen ? 1 : 0) != 0;
        resolutionIndex = Math.Max(CurrentResolution, PlayerPrefs.GetInt(Key(ResolutionKey), CurrentResolution));
        loaded = true;
        Notify();
    }

    public static void Save()
    {
        EnsureLoaded();
        PlayerPrefs.SetFloat(Key(MasterVolumeKey), masterVolume);
        PlayerPrefs.SetFloat(Key(MusicVolumeKey), musicVolume);
        PlayerPrefs.SetFloat(Key(SensitivityKey), sensitivity);
        PlayerPrefs.SetInt(Key(InvertYKey), invertY ? 1 : 0);
        PlayerPrefs.SetInt(Key(FullscreenKey), fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(Key(ResolutionKey), resolutionIndex);
        PlayerPrefs.Save();
    }

    /// <summary>Restores every default in memory. Call Save to keep them.</summary>
    public static void ResetToDefaults()
    {
        masterVolume = DefaultMasterVolume;
        musicVolume = DefaultMusicVolume;
        sensitivity = DefaultSensitivity;
        invertY = false;
        fullscreen = true;
        resolutionIndex = CurrentResolution;
        loaded = true;
        Notify();
    }

    /// <summary>Removes every stored setting under the current prefix.</summary>
    public static void DeleteStored()
    {
        PlayerPrefs.DeleteKey(Key(MasterVolumeKey));
        PlayerPrefs.DeleteKey(Key(MusicVolumeKey));
        PlayerPrefs.DeleteKey(Key(SensitivityKey));
        PlayerPrefs.DeleteKey(Key(InvertYKey));
        PlayerPrefs.DeleteKey(Key(FullscreenKey));
        PlayerPrefs.DeleteKey(Key(ResolutionKey));
        loaded = false;
    }

    public static void ApplyAudio()
    {
        AudioListener.volume = MasterVolume;
    }

    /// <summary>Applies fullscreen and, when one was chosen, the saved resolution.</summary>
    public static void ApplyDisplay()
    {
        var sizes = DisplayOptions.Sizes(Screen.resolutions);
        int index = ResolutionIndex;
        if (index >= 0 && index < sizes.Count)
        {
            Screen.SetResolution(sizes[index].x, sizes[index].y, Fullscreen);
        }
        else
        {
            Screen.fullScreen = Fullscreen;
        }
    }

    private static string Key(string name)
    {
        return storageKeyPrefix + name;
    }

    private static void EnsureLoaded()
    {
        if (!loaded)
        {
            Load();
        }
    }

    private static void Notify()
    {
        var handler = Changed;
        if (handler != null)
        {
            handler();
        }
    }
}

using UnityEngine;

/// <summary>
/// Loads the saved settings when the game starts, applies the master volume, and keeps it
/// applied whenever a setting changes. Display settings are applied only once the player
/// has saved some, so a first launch keeps the player's launcher choice.
/// </summary>
public static class GameSettingsBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        GameSettings.Changed -= GameSettings.ApplyAudio;
        GameSettings.Changed += GameSettings.ApplyAudio;
        GameSettings.Load();
        if (GameSettings.HasSavedDisplay)
        {
            GameSettings.ApplyDisplay();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Best score per level, stored in PlayerPrefs as "best_&lt;scene name&gt;".
/// </summary>
public static class LevelProgress
{
    public const int NeverCleared = -1;
    private const string DefaultPrefix = "best_";
    private static string storageKeyPrefix = DefaultPrefix;

    /// <summary>The PlayerPrefs key prefix. Tests point it at a scratch prefix.</summary>
    public static string StorageKeyPrefix
    {
        get { return storageKeyPrefix; }
        set { storageKeyPrefix = string.IsNullOrEmpty(value) ? DefaultPrefix : value; }
    }

    /// <summary>The best score for the level, or NeverCleared (-1).</summary>
    public static int GetBest(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            return NeverCleared;
        }
        return PlayerPrefs.GetInt(Key(sceneName), NeverCleared);
    }

    /// <summary>Records a clear. Returns true when the score beats the stored best.</summary>
    public static bool RecordClear(string sceneName, int score)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            return false;
        }
        int safeScore = Mathf.Max(0, score);
        int best = GetBest(sceneName);
        if (best != NeverCleared && safeScore <= best)
        {
            return false;
        }
        PlayerPrefs.SetInt(Key(sceneName), safeScore);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>True once the level has been cleared at least once.</summary>
    public static bool HasCleared(string sceneName)
    {
        return GetBest(sceneName) != NeverCleared;
    }

    /// <summary>
    /// Levels open in order: a level with no required scene (the first) is always open,
    /// any other opens once its required scene has been cleared.
    /// </summary>
    public static bool IsUnlocked(string requiredScene)
    {
        return string.IsNullOrEmpty(requiredScene) || HasCleared(requiredScene);
    }

    /// <summary>The scene that must be cleared before the level at index, or null for the first.</summary>
    public static string RequiredScene(IList<string> orderedScenes, int index)
    {
        if (orderedScenes == null || index <= 0 || index >= orderedScenes.Count)
        {
            return null;
        }
        return orderedScenes[index - 1];
    }

    public static void Clear(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            PlayerPrefs.DeleteKey(Key(sceneName));
        }
    }

    private static string Key(string sceneName)
    {
        return storageKeyPrefix + sceneName;
    }
}

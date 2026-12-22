using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode tests for the UI logic: settings, level progress, results text, level flow and
/// navigation history. Each test uses scratch PlayerPrefs prefixes and deletes them.
/// </summary>
public class UILogicTests
{
    private const string SettingsPrefix = "test.settings.";
    private const string ProgressPrefix = "test.best_";
    private const string Scene = "TestLevel";

    private string savedSettingsPrefix;
    private string savedProgressPrefix;

    [SetUp]
    public void SetUp()
    {
        savedSettingsPrefix = GameSettings.StorageKeyPrefix;
        savedProgressPrefix = LevelProgress.StorageKeyPrefix;
        GameSettings.StorageKeyPrefix = SettingsPrefix;
        LevelProgress.StorageKeyPrefix = ProgressPrefix;
        GameSettings.DeleteStored();
        LevelProgress.Clear(Scene);
    }

    [TearDown]
    public void TearDown()
    {
        GameSettings.DeleteStored();
        LevelProgress.Clear(Scene);
        PlayerPrefs.Save();
        GameSettings.StorageKeyPrefix = savedSettingsPrefix;
        LevelProgress.StorageKeyPrefix = savedProgressPrefix;
    }

    [Test]
    public void Load_WithNothingStored_UsesDefaults()
    {
        GameSettings.Load();

        Assert.AreEqual(0.8f, GameSettings.MasterVolume, 1e-5f);
        Assert.AreEqual(0.7f, GameSettings.MusicVolume, 1e-5f);
        Assert.AreEqual(1f, GameSettings.Sensitivity, 1e-5f);
        Assert.IsFalse(GameSettings.InvertY);
        Assert.AreEqual(-1, GameSettings.ResolutionIndex);
        Assert.IsFalse(GameSettings.HasSavedDisplay);
    }

    [Test]
    public void Load_ClampsOutOfRangeValues()
    {
        PlayerPrefs.SetFloat(SettingsPrefix + "masterVolume", 4f);
        PlayerPrefs.SetFloat(SettingsPrefix + "musicVolume", -2f);
        PlayerPrefs.SetFloat(SettingsPrefix + "sensitivity", 99f);
        PlayerPrefs.SetInt(SettingsPrefix + "resolutionIndex", -7);

        GameSettings.Load();

        Assert.AreEqual(1f, GameSettings.MasterVolume, 1e-5f);
        Assert.AreEqual(0f, GameSettings.MusicVolume, 1e-5f);
        Assert.AreEqual(3f, GameSettings.Sensitivity, 1e-5f);
        Assert.AreEqual(-1, GameSettings.ResolutionIndex);
    }

    [Test]
    public void Setters_ClampValues()
    {
        GameSettings.Load();

        GameSettings.Sensitivity = 0.01f;
        GameSettings.MasterVolume = 1.5f;
        GameSettings.MusicVolume = float.NaN;

        Assert.AreEqual(0.25f, GameSettings.Sensitivity, 1e-5f);
        Assert.AreEqual(1f, GameSettings.MasterVolume, 1e-5f);
        Assert.AreEqual(0f, GameSettings.MusicVolume, 1e-5f);
    }

    [Test]
    public void SaveThenLoad_RoundTripsEveryValue()
    {
        GameSettings.Load();
        GameSettings.MasterVolume = 0.3f;
        GameSettings.MusicVolume = 0.45f;
        GameSettings.Sensitivity = 2.5f;
        GameSettings.InvertY = true;
        GameSettings.Fullscreen = false;
        GameSettings.ResolutionIndex = 2;
        GameSettings.Save();

        GameSettings.ResetToDefaults();
        GameSettings.Load();

        Assert.AreEqual(0.3f, GameSettings.MasterVolume, 1e-5f);
        Assert.AreEqual(0.45f, GameSettings.MusicVolume, 1e-5f);
        Assert.AreEqual(2.5f, GameSettings.Sensitivity, 1e-5f);
        Assert.IsTrue(GameSettings.InvertY);
        Assert.IsFalse(GameSettings.Fullscreen);
        Assert.AreEqual(2, GameSettings.ResolutionIndex);
        Assert.IsTrue(GameSettings.HasSavedDisplay);
    }

    [Test]
    public void ResetToDefaults_RestoresDefaultsAndRaisesChanged()
    {
        GameSettings.Load();
        GameSettings.Sensitivity = 2f;
        int raised = 0;
        System.Action onChanged = () => raised++;
        GameSettings.Changed += onChanged;
        try
        {
            GameSettings.ResetToDefaults();
        }
        finally
        {
            GameSettings.Changed -= onChanged;
        }

        Assert.AreEqual(1f, GameSettings.Sensitivity, 1e-5f);
        Assert.AreEqual(1, raised);
    }

    [Test]
    public void GetBest_NeverCleared_ReturnsMinusOne()
    {
        Assert.AreEqual(-1, LevelProgress.GetBest(Scene));
        Assert.AreEqual(-1, LevelProgress.GetBest(null));
    }

    [Test]
    public void RecordClear_OnlyAHigherScoreIsANewBest()
    {
        Assert.IsTrue(LevelProgress.RecordClear(Scene, 0), "first clear, even with 0 points");
        Assert.AreEqual(0, LevelProgress.GetBest(Scene));

        Assert.IsTrue(LevelProgress.RecordClear(Scene, 120));
        Assert.IsFalse(LevelProgress.RecordClear(Scene, 120), "a tie is not a new best");
        Assert.IsFalse(LevelProgress.RecordClear(Scene, 80));
        Assert.AreEqual(120, LevelProgress.GetBest(Scene));
    }

    [Test]
    public void ResultsTime_FormatsMinutesAndSeconds()
    {
        Assert.AreEqual("00:00", ResultsFormat.Time(0f));
        Assert.AreEqual("00:59", ResultsFormat.Time(59.9f));
        Assert.AreEqual("01:01", ResultsFormat.Time(61f));
        Assert.AreEqual("60:00", ResultsFormat.Time(3600f));
        Assert.AreEqual("00:00", ResultsFormat.Time(-5f));
        Assert.AreEqual("00:00", ResultsFormat.Time(float.NaN));
    }

    [Test]
    public void ResultsBest_ShowsDashWhenNeverCleared()
    {
        Assert.AreEqual("-", ResultsFormat.Best(-1));
        Assert.AreEqual("250", ResultsFormat.Best(250));
    }

    [Test]
    public void NextSceneIndex_WrapsToMainMenuAfterLastScene()
    {
        Assert.AreEqual(2, LevelFlow.NextSceneIndex(1, 4));
        Assert.AreEqual(3, LevelFlow.NextSceneIndex(2, 4));
        Assert.AreEqual(0, LevelFlow.NextSceneIndex(3, 4));
        Assert.AreEqual(0, LevelFlow.NextSceneIndex(-1, 4));
        Assert.IsTrue(LevelFlow.IsLastScene(3, 4));
        Assert.IsFalse(LevelFlow.IsLastScene(2, 4));
    }

    [Test]
    public void UniqueSizes_DropsDuplicatesAndSorts()
    {
        var input = new List<Vector2Int>
        {
            new Vector2Int(1920, 1080),
            new Vector2Int(1280, 720),
            new Vector2Int(1920, 1080),
            new Vector2Int(0, 0),
        };

        List<Vector2Int> sizes = DisplayOptions.UniqueSizes(input);

        Assert.AreEqual(2, sizes.Count);
        Assert.AreEqual(new Vector2Int(1280, 720), sizes[0]);
        Assert.AreEqual(new Vector2Int(1920, 1080), sizes[1]);
        Assert.AreEqual(1, DisplayOptions.IndexOf(sizes, 1920, 1080));
    }

    [Test]
    public void History_PopsInReverseOrder()
    {
        var history = new UINavigationHistory();
        history.Push(0, null);
        history.Push(4, null);

        UINavigationHistory.Entry entry;
        Assert.IsTrue(history.TryPop(out entry));
        Assert.AreEqual(4, entry.page);
        Assert.IsTrue(history.TryPop(out entry));
        Assert.AreEqual(0, entry.page);
        Assert.AreEqual(0, history.Count);
    }

    [Test]
    public void GoBack_OnRoot_ReturnsFalse()
    {
        var history = new UINavigationHistory();

        UINavigationHistory.Entry entry;
        Assert.IsFalse(history.TryPop(out entry));
        Assert.AreEqual(-1, entry.page);
    }

    [Test]
    public void History_ClearEmptiesTheStack()
    {
        var history = new UINavigationHistory();
        history.Push(1, null);
        history.Push(2, null);

        history.Clear();

        Assert.AreEqual(0, history.Count);
    }

    [Test]
    public void History_AllowsOneNavigationPerFrame()
    {
        var history = new UINavigationHistory();

        Assert.IsTrue(history.TryBeginNavigation(10));
        Assert.IsFalse(history.TryBeginNavigation(10), "a second step in the same frame");
        Assert.IsTrue(history.TryBeginNavigation(11));
    }

    // ---------- Review follow-ups ----------

    private static readonly List<Vector2Int> ThreeSizes = new List<Vector2Int>
    {
        new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440)
    };

    [Test]
    public void StepResolution_WithinList_MovesAndStopsAtTheEnds()
    {
        var current = new Vector2Int(1920, 1080);

        Assert.AreEqual(2, DisplayOptions.StepIndex(ThreeSizes, 1, current, 1));
        Assert.AreEqual(0, DisplayOptions.StepIndex(ThreeSizes, 1, current, -1));
        Assert.AreEqual(-1, DisplayOptions.StepIndex(ThreeSizes, 2, current, 1));
        Assert.AreEqual(-1, DisplayOptions.StepIndex(ThreeSizes, 0, current, -1));
    }

    [Test]
    public void StepResolution_FromAWindowSizeNotInTheList_PicksTheNearestSize()
    {
        var window = new Vector2Int(1600, 900);

        Assert.AreEqual(1, DisplayOptions.StepIndex(ThreeSizes, -1, window, 1));
        Assert.AreEqual(0, DisplayOptions.StepIndex(ThreeSizes, -1, window, -1));
        Assert.AreEqual(-1, DisplayOptions.StepIndex(ThreeSizes, -1, new Vector2Int(4000, 3000), 1));
        Assert.AreEqual(-1, DisplayOptions.StepIndex(ThreeSizes, -1, new Vector2Int(640, 480), -1));
        Assert.AreEqual(-1, DisplayOptions.StepIndex(new List<Vector2Int>(), -1, window, 1));
    }

    [Test]
    public void ClampSensitivity_NaN_FallsBackToTheDefault()
    {
        Assert.AreEqual(GameSettings.DefaultSensitivity, GameSettings.ClampSensitivity(float.NaN));
    }

    [Test]
    public void RecordClear_WithoutASceneName_RecordsNothing()
    {
        Assert.IsFalse(LevelProgress.RecordClear(null, 10));
        Assert.IsFalse(LevelProgress.RecordClear("", 10));
    }

    [Test]
    public void RecordClear_NegativeScore_IsStoredAsZero()
    {
        Assert.IsTrue(LevelProgress.RecordClear(Scene, -5));
        Assert.AreEqual(0, LevelProgress.GetBest(Scene));
    }

    [Test]
    public void History_IgnoresInvalidPages()
    {
        var history = new UINavigationHistory();

        history.Push(-1, null);

        Assert.AreEqual(0, history.Count);
    }

    // ---------- Level locking ----------

    [Test]
    public void IsUnlocked_TheFirstLevel_IsAlwaysOpen()
    {
        Assert.IsTrue(LevelProgress.IsUnlocked(null));
        Assert.IsTrue(LevelProgress.IsUnlocked(""));
    }

    [Test]
    public void IsUnlocked_ALaterLevel_OpensOnlyOnceThePreviousOneIsCleared()
    {
        Assert.IsFalse(LevelProgress.IsUnlocked(Scene));

        LevelProgress.RecordClear(Scene, 0);

        Assert.IsTrue(LevelProgress.IsUnlocked(Scene));
    }

    [Test]
    public void RequiredLevelIndex_FollowsBuildOrder()
    {
        Assert.AreEqual(-1, LevelFlow.RequiredLevelIndex(LevelFlow.MainMenuIndex));
        Assert.AreEqual(-1, LevelFlow.RequiredLevelIndex(LevelFlow.FirstLevelIndex));
        Assert.AreEqual(1, LevelFlow.RequiredLevelIndex(2));
        Assert.AreEqual(2, LevelFlow.RequiredLevelIndex(3));
    }

    [Test]
    public void RequiredScene_IsThePreviousLevelInOrder()
    {
        string[] order = { "Level1", "Level2", "Level3" };

        Assert.IsNull(LevelProgress.RequiredScene(order, 0));
        Assert.AreEqual("Level1", LevelProgress.RequiredScene(order, 1));
        Assert.AreEqual("Level2", LevelProgress.RequiredScene(order, 2));
        Assert.IsNull(LevelProgress.RequiredScene(order, 3));
        Assert.IsNull(LevelProgress.RequiredScene(null, 1));
    }
}

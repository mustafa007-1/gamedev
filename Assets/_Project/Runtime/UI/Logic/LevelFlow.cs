/// <summary>
/// Which scene follows which. Build Settings order is MainMenu (0), Level1, Level2, Level3.
/// </summary>
public static class LevelFlow
{
    public const int MainMenuIndex = 0;

    /// <summary>The next scene's build index, or the main menu after the last scene.</summary>
    public static int NextSceneIndex(int current, int sceneCount)
    {
        int next = current + 1;
        if (current < 0 || next >= sceneCount)
        {
            return MainMenuIndex;
        }
        return next;
    }

    /// <summary>True when the scene is the last one in Build Settings.</summary>
    public static bool IsLastScene(int current, int sceneCount)
    {
        return current >= 0 && current == sceneCount - 1;
    }
}

/// <summary>
/// Text formatting for the results screen.
/// </summary>
public static class ResultsFormat
{
    /// <summary>Whole seconds as "mm:ss". Negative or invalid input shows 00:00.</summary>
    public static string Time(float seconds)
    {
        if (float.IsNaN(seconds) || seconds < 0f)
        {
            seconds = 0f;
        }
        if (seconds > int.MaxValue)
        {
            seconds = int.MaxValue;
        }
        int total = (int)seconds;
        int minutes = total / 60;
        int remainder = total % 60;
        return minutes.ToString("00") + ":" + remainder.ToString("00");
    }

    /// <summary>A best score for display: a dash when the level was never cleared.</summary>
    public static string Best(int best)
    {
        return best < 0 ? "-" : best.ToString();
    }
}

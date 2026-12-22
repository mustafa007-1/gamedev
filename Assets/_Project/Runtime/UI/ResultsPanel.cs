using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The victory or defeat page: this level's score, the level best, kills and time.
/// Filled in each time the page is shown.
/// </summary>
public class ResultsPanel : MonoBehaviour
{
    [Tooltip("Victory shows the New Best tag and the Next Level button")]
    public bool victory = true;

    public Text scoreValue;
    public Text bestValue;
    public Text killsValue;
    public Text timeValue;
    [Tooltip("Shown when this clear beat the level's best")]
    public GameObject newBestTag;
    [Tooltip("The Next Level button's label: it reads Main Menu after the last level")]
    public Text nextLevelLabel;

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        GameManager manager = GameManager.instance;
        Scene scene = SceneManager.GetActiveScene();

        SetText(scoreValue, manager != null ? manager.LevelScore.ToString() : "0");
        SetText(bestValue, ResultsFormat.Best(LevelProgress.GetBest(scene.name)));
        SetText(killsValue, manager != null ? manager.kills.ToString() : "0");
        SetText(timeValue, ResultsFormat.Time(manager != null ? manager.LevelTime : 0f));

        if (newBestTag != null)
        {
            newBestTag.SetActive(victory && manager != null && manager.lastClearWasNewBest);
        }
        bool last = LevelFlow.IsLastScene(scene.buildIndex, SceneManager.sceneCountInBuildSettings);
        SetText(nextLevelLabel, last ? "Main Menu" : "Next Level");
    }

    private static void SetText(Text text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }
}

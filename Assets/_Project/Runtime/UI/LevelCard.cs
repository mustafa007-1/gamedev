using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One card on the Level Select page: shows the level's best score and starts the level.
/// </summary>
public class LevelCard : MonoBehaviour
{
    [Tooltip("The scene this card loads, as named in Build Settings")]
    public string sceneName;
    [Tooltip("Shows the best score, or that the level has not been cleared")]
    public Text bestText;

    private void OnEnable()
    {
        if (bestText != null)
        {
            int best = LevelProgress.GetBest(sceneName);
            bestText.text = best < 0 ? "Not cleared yet" : "Best  " + best;
        }
    }

    /// <summary>Starts a fresh run at this level.</summary>
    public void Play()
    {
        if (UIManager.Current != null)
        {
            UIManager.Current.StartLevel(sceneName);
        }
    }
}

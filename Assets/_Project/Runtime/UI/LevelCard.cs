using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One card on the Level Select page. Shows the level's best score and starts the level.
/// Levels open in order: until the required level is cleared the card shows a lock, says
/// what to clear first, and cannot be started. It stays selectable, so a gamepad player can
/// still move onto it and read why it is locked.
/// </summary>
public class LevelCard : MonoBehaviour
{
    [Tooltip("The scene this card loads, as named in Build Settings")]
    public string sceneName;
    [Tooltip("The scene to clear before this one opens. Empty for the first level.")]
    public string requiredScene;
    [Tooltip("How the required level is named on the card, e.g. \"Level 1\"")]
    public string requiredLabel;
    [Tooltip("Shows the best score, that the level has not been cleared, or what to clear first")]
    public Text bestText;
    [Tooltip("Shown over the card while the level is locked")]
    public GameObject lockOverlay;

    public bool IsUnlocked
    {
        get { return LevelProgress.IsUnlocked(requiredScene); }
    }

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        bool unlocked = IsUnlocked;
        if (lockOverlay != null)
        {
            lockOverlay.SetActive(!unlocked);
        }
        if (bestText == null)
        {
            return;
        }
        if (!unlocked)
        {
            bestText.text = "Clear " + (string.IsNullOrEmpty(requiredLabel) ? requiredScene : requiredLabel) + " first";
            return;
        }
        int best = LevelProgress.GetBest(sceneName);
        bestText.text = best < 0 ? "Not cleared yet" : "Best  " + best;
    }

    /// <summary>Starts a fresh run at this level, if it is open.</summary>
    public void Play()
    {
        if (!IsUnlocked || UIManager.Current == null)
        {
            return;
        }
        UIManager.Current.StartLevel(sceneName);
    }
}

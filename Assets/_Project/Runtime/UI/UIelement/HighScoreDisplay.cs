using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles updating the high score display
/// </summary>
public class HighScoreDisplay : UIelement
{
    [Header("References")]
    [Tooltip("The text that displays the high score")]
    public Text displayText = null;
    [Tooltip("The text shown before the number")]
    public string prefix = "High: ";

    /// <summary>
    /// Description:
    /// Updates the display text with the higch score value
    /// Input:
    /// none
    /// Return:
    /// void (no return)
    /// </summary>
    public void DisplayHighScore()
    {
        if (displayText != null)
        {
            // The main menu has no GameManager, so read the saved high score directly.
            int highScore = GameManager.instance != null
                ? GameManager.instance.highScore
                : PlayerPrefs.GetInt("highscore", 0);
            displayText.text = prefix + highScore.ToString();
        }
    }

    /// <summary>
    /// Description:
    /// Updates the UI element according to this class
    /// Input:
    /// none
    /// Return:
    /// void (no return)
    /// </summary>
    public override void UpdateUI()
    {
        // This calls the base update UI function from the UIelement class
        base.UpdateUI();

        // The remaining code is only called for this sub-class of UIelement and not others
        DisplayHighScore();
    }
}

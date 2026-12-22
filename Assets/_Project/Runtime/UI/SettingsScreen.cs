using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The settings page: volume, look sensitivity, invert Y, fullscreen and resolution.
/// Changes apply at once and are saved when the page closes.
/// </summary>
public class SettingsScreen : MonoBehaviour
{
    [Header("Audio")]
    public Slider masterVolumeSlider;
    public Text masterVolumeValue;
    public Slider musicVolumeSlider;
    public Text musicVolumeValue;

    [Header("Controls")]
    public Slider sensitivitySlider;
    public Text sensitivityValue;
    public Toggle invertYToggle;

    [Header("Display")]
    public Toggle fullscreenToggle;
    public Text resolutionValue;
    public Button resolutionPrevious;
    public Button resolutionNext;

    [Header("Other")]
    public Button resetButton;

    private List<Vector2Int> sizes = new List<Vector2Int>();

    private void OnEnable()
    {
        sizes = DisplayOptions.Sizes(Screen.resolutions);
        ConfigureSliders();
        Refresh();
        AddListeners();
    }

    private void OnDisable()
    {
        RemoveListeners();
        GameSettings.Save();
    }

    private void ConfigureSliders()
    {
        SetRange(masterVolumeSlider, 0f, 1f);
        SetRange(musicVolumeSlider, 0f, 1f);
        SetRange(sensitivitySlider, GameSettings.MinSensitivity, GameSettings.MaxSensitivity);
    }

    private static void SetRange(Slider slider, float min, float max)
    {
        if (slider == null)
        {
            return;
        }
        slider.wholeNumbers = false;
        slider.minValue = min;
        slider.maxValue = max;
    }

    /// <summary>Shows the stored values without raising change events.</summary>
    public void Refresh()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        }
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        }
        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(GameSettings.Sensitivity);
        }
        if (invertYToggle != null)
        {
            invertYToggle.SetIsOnWithoutNotify(GameSettings.InvertY);
        }
        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        }
        RefreshLabels();
    }

    private void RefreshLabels()
    {
        SetText(masterVolumeValue, Percent(GameSettings.MasterVolume));
        SetText(musicVolumeValue, Percent(GameSettings.MusicVolume));
        SetText(sensitivityValue, GameSettings.Sensitivity.ToString("0.00") + "x");

        int index = ShownResolutionIndex();
        bool hasSizes = index >= 0 && index < sizes.Count;
        SetText(resolutionValue, hasSizes ? DisplayOptions.Label(sizes[index]) : "Current");
        SetInteractable(resolutionPrevious, StepTarget(-1) >= 0);
        SetInteractable(resolutionNext, StepTarget(1) >= 0);
    }

    private int ShownResolutionIndex()
    {
        int stored = GameSettings.ResolutionIndex;
        if (stored >= 0 && stored < sizes.Count)
        {
            return stored;
        }
        return DisplayOptions.IndexOf(sizes, Screen.width, Screen.height);
    }

    private void AddListeners()
    {
        if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(OnMasterVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(OnMusicVolume);
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(OnSensitivity);
        if (invertYToggle != null) invertYToggle.onValueChanged.AddListener(OnInvertY);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(OnFullscreen);
        if (resolutionPrevious != null) resolutionPrevious.onClick.AddListener(PreviousResolution);
        if (resolutionNext != null) resolutionNext.onClick.AddListener(NextResolution);
        if (resetButton != null) resetButton.onClick.AddListener(ResetToDefaults);
    }

    private void RemoveListeners()
    {
        if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolume);
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.RemoveListener(OnSensitivity);
        if (invertYToggle != null) invertYToggle.onValueChanged.RemoveListener(OnInvertY);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.RemoveListener(OnFullscreen);
        if (resolutionPrevious != null) resolutionPrevious.onClick.RemoveListener(PreviousResolution);
        if (resolutionNext != null) resolutionNext.onClick.RemoveListener(NextResolution);
        if (resetButton != null) resetButton.onClick.RemoveListener(ResetToDefaults);
    }

    private void OnMasterVolume(float value)
    {
        GameSettings.MasterVolume = value;
        RefreshLabels();
    }

    private void OnMusicVolume(float value)
    {
        GameSettings.MusicVolume = value;
        RefreshLabels();
    }

    private void OnSensitivity(float value)
    {
        GameSettings.Sensitivity = value;
        RefreshLabels();
    }

    private void OnInvertY(bool isOn)
    {
        GameSettings.InvertY = isOn;
    }

    private void OnFullscreen(bool isOn)
    {
        GameSettings.Fullscreen = isOn;
        GameSettings.ApplyDisplay();
    }

    public void PreviousResolution()
    {
        StepResolution(-1);
    }

    public void NextResolution()
    {
        StepResolution(1);
    }

    private int StepTarget(int step)
    {
        return DisplayOptions.StepIndex(sizes, ShownResolutionIndex(), new Vector2Int(Screen.width, Screen.height), step);
    }

    private void StepResolution(int step)
    {
        int next = StepTarget(step);
        if (next < 0)
        {
            return;
        }
        GameSettings.ResolutionIndex = next;
        GameSettings.ApplyDisplay();
        RefreshLabels();
    }

    public void ResetToDefaults()
    {
        GameSettings.ResetToDefaults();
        GameSettings.ApplyDisplay();
        Refresh();
    }

    private static string Percent(float value)
    {
        return Mathf.RoundToInt(value * 100f) + "%";
    }

    private static void SetText(Text text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }

    private static void SetInteractable(Selectable selectable, bool interactable)
    {
        if (selectable != null)
        {
            selectable.interactable = interactable;
        }
    }
}

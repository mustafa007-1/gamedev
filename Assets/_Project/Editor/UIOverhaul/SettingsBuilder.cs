using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UIOverhaulTools
{
    /// <summary>
    /// The settings page, shared by the main menu and the pause menu: audio, controls and
    /// display rows, then Reset and Back.
    /// </summary>
    internal static class SettingsBuilder
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 PanelSize = new Vector2(1120f, 900f);
        private const float RowHeight = 66f;
        private const float LabelX = 90f;
        private const float ControlX = 470f;
        private const float SliderWidth = 440f;
        private const float ValueWidth = 110f;

        public static UIPage Build(UIFactory factory, Transform root, UIManager manager, string hint)
        {
            UIPage page = factory.Page(root, UIOverhaulStyle.SettingsPage);
            UIFactory.Fill(page.transform, "Dim", null, UIOverhaulStyle.Dim);
            Image panel = factory.Panel(page.transform, "Panel", Center, Vector2.zero, PanelSize);
            Transform p = panel.transform;
            Vector2 top = new Vector2(0f, 1f);

            UIFactory.Title(p, "SETTINGS", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 84f));

            float y = -150f;
            UIFactory.Heading(p, "AudioHeading", "AUDIO", top, new Vector2(LabelX, y), new Vector2(600f, 44f), TextAnchor.MiddleLeft);
            y -= 52f;
            Text masterValue;
            Slider master = SliderRow(factory, p, "Master volume", y, out masterValue);
            y -= RowHeight;
            Text musicValue;
            Slider music = SliderRow(factory, p, "Music volume", y, out musicValue);
            y -= RowHeight + 14f;

            UIFactory.Heading(p, "ControlsHeading", "CONTROLS", top, new Vector2(LabelX, y), new Vector2(600f, 44f), TextAnchor.MiddleLeft);
            y -= 52f;
            Text sensitivityValue;
            Slider sensitivity = SliderRow(factory, p, "Look sensitivity", y, out sensitivityValue);
            y -= RowHeight;
            Toggle invert = ToggleRow(factory, p, "Invert look (Y axis)", y);
            y -= RowHeight + 14f;

            UIFactory.Heading(p, "DisplayHeading", "DISPLAY", top, new Vector2(LabelX, y), new Vector2(600f, 44f), TextAnchor.MiddleLeft);
            y -= 52f;
            Toggle fullscreen = ToggleRow(factory, p, "Fullscreen", y);
            y -= RowHeight;
            Text resolutionValue;
            Button previous;
            Button next;
            ResolutionRow(factory, p, y, out previous, out resolutionValue, out next);

            Vector2 bottom = new Vector2(0.5f, 0f);
            Button reset = factory.Button(p, "ResetButton", "RESET", bottom, new Vector2(-170f, 70f), UIOverhaulStyle.ButtonSizeSmall);
            Button back = factory.Button(p, "BackButton", "BACK", bottom, new Vector2(170f, 70f), UIOverhaulStyle.ButtonSizeSmall);
            UIFactory.OnClick(back, manager.GoBackFromButton);
            UIFactory.MarkAsBack(back);

            HintText(p, hint);

            SettingsScreen screen = page.gameObject.AddComponent<SettingsScreen>();
            screen.masterVolumeSlider = master;
            screen.masterVolumeValue = masterValue;
            screen.musicVolumeSlider = music;
            screen.musicVolumeValue = musicValue;
            screen.sensitivitySlider = sensitivity;
            screen.sensitivityValue = sensitivityValue;
            screen.invertYToggle = invert;
            screen.fullscreenToggle = fullscreen;
            screen.resolutionValue = resolutionValue;
            screen.resolutionPrevious = previous;
            screen.resolutionNext = next;
            screen.resetButton = reset;

            // The defaults, so the page reads correctly before SettingsScreen loads the saved values.
            SetRange(master, 0f, 1f, GameSettings.DefaultMasterVolume);
            SetRange(music, 0f, 1f, GameSettings.DefaultMusicVolume);
            SetRange(sensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.DefaultSensitivity);
            masterValue.text = "80%";
            musicValue.text = "70%";
            sensitivityValue.text = "1.00x";
            resolutionValue.text = "Current";
            fullscreen.isOn = true;

            WireNavigation(master, music, sensitivity, invert, fullscreen, previous, next, reset, back);
            page.defaultSelected = master.gameObject;
            return page;
        }

        private static void SetRange(Slider slider, float min, float max, float value)
        {
            slider.wholeNumbers = false;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
        }

        private static Text RowLabel(Transform panel, string text, float y)
        {
            return UIFactory.Body(panel, text + " Label", text, new Vector2(0f, 1f), new Vector2(LabelX, y),
                new Vector2(ControlX - LabelX - 20f, RowHeight - 6f), TextAnchor.MiddleLeft);
        }

        private static Slider SliderRow(UIFactory factory, Transform panel, string label, float y, out Text value)
        {
            RowLabel(panel, label, y);
            Vector2 anchor = new Vector2(0f, 1f);
            Slider slider = factory.Slider(panel, label + " Slider", anchor, new Vector2(ControlX, y - 11f),
                new Vector2(SliderWidth, 44f));
            value = UIFactory.Body(panel, label + " Value", "", anchor, new Vector2(ControlX + SliderWidth + 30f, y),
                new Vector2(ValueWidth, RowHeight - 6f), TextAnchor.MiddleLeft);
            return slider;
        }

        private static Toggle ToggleRow(UIFactory factory, Transform panel, string label, float y)
        {
            RowLabel(panel, label, y);
            return factory.Toggle(panel, label + " Toggle", new Vector2(0f, 1f), new Vector2(ControlX, y - 3f));
        }

        private static void ResolutionRow(UIFactory factory, Transform panel, float y, out Button previous,
            out Text value, out Button next)
        {
            RowLabel(panel, "Resolution", y);
            Vector2 anchor = new Vector2(0f, 1f);
            Vector2 arrowSize = new Vector2(64f, 56f);
            previous = factory.Button(panel, "ResolutionPrevious", "<", anchor, new Vector2(ControlX, y - 3f), arrowSize);
            value = UIFactory.Body(panel, "Resolution Value", "", anchor, new Vector2(ControlX + 76f, y),
                new Vector2(SliderWidth - 152f, RowHeight - 6f), TextAnchor.MiddleCenter);
            next = factory.Button(panel, "ResolutionNext", ">", anchor, new Vector2(ControlX + SliderWidth - 64f, y - 3f), arrowSize);
            UseArrowFont(previous);
            UseArrowFont(next);
        }

        /// <summary>The arrows read better in the body face than in the wide display face.</summary>
        private static void UseArrowFont(Button button)
        {
            Text label = UIFactory.ButtonLabel(button);
            label.font = UIOverhaulStyle.BodyFont;
            label.fontStyle = FontStyle.Bold;
            label.resizeTextForBestFit = false;
            label.fontSize = 34;
            UIFactory.Record(label);
        }

        /// <summary>A key hint in the panel's bottom-left corner, such as "Esc  Back".</summary>
        internal static void HintText(Transform panel, string hint)
        {
            if (string.IsNullOrEmpty(hint))
            {
                return;
            }
            Text text = UIFactory.Label(panel, "Hint", hint, UIOverhaulStyle.BodyFont, UIOverhaulStyle.SmallSize,
                UIOverhaulStyle.CreamMuted, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-36f, 14f),
                new Vector2(420f, 40f));
            text.name = "Hint";
        }

        private static void WireNavigation(Slider master, Slider music, Slider sensitivity, Toggle invert,
            Toggle fullscreen, Button previous, Button next, Button reset, Button back)
        {
            // Sliders keep left and right free, so those keys move the slider.
            UIFactory.SetNavigation(master, back, music, null, null);
            UIFactory.SetNavigation(music, master, sensitivity, null, null);
            UIFactory.SetNavigation(sensitivity, music, invert, null, null);
            UIFactory.SetNavigation(invert, sensitivity, fullscreen, null, null);
            UIFactory.SetNavigation(fullscreen, invert, previous, null, null);
            UIFactory.SetNavigation(previous, fullscreen, reset, next, next);
            UIFactory.SetNavigation(next, fullscreen, back, previous, previous);
            UIFactory.SetNavigation(reset, previous, master, back, back);
            UIFactory.SetNavigation(back, next, master, reset, reset);
        }

        /// <summary>Selectables on the page, in reading order (for the focus check).</summary>
        internal static List<Selectable> Controls(UIPage page)
        {
            return new List<Selectable>(page.GetComponentsInChildren<Selectable>(true));
        }
    }
}

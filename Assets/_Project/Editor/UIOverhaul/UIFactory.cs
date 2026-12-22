using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UIOverhaulTools
{
    /// <summary>
    /// Builds uGUI widgets in the Hivewreck style: pages, subsurface panels, labels, buttons
    /// (instances of UIButton.prefab), sliders, toggles, and the navigation between them.
    /// </summary>
    internal sealed class UIFactory
    {
        private const int UILayer = 5;
        private const float LabelPadding = 14f;

        private readonly UIOverhaulKit kit;

        public UIFactory(UIOverhaulKit kit)
        {
            this.kit = kit;
        }

        public UIOverhaulKit Kit
        {
            get { return kit; }
        }

        // ---------- Layout ----------

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Anchors and pivots at the same point, then offsets by pos.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
        }

        // ---------- Pages and surfaces ----------

        /// <summary>A full-screen page with a fade-in transition.</summary>
        public UIPage Page(Transform root, string name)
        {
            RectTransform rect = Rect(name, root);
            Stretch(rect);
            rect.gameObject.AddComponent<CanvasGroup>();
            rect.gameObject.AddComponent<UIScreenTransition>();
            return rect.gameObject.AddComponent<UIPage>();
        }

        /// <summary>A dark subsurface (Hive Shadow) panel. It blocks clicks to what is behind.</summary>
        public Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform rect = Rect(name, parent);
            Place(rect, anchor, pos, size);
            Image image = rect.gameObject.AddComponent<Image>();
            UISubsurfaceTools.UISubsurfaceSetup.StyleImage(image, kit.HiveShadow);
            rect.gameObject.AddComponent<UISubsurfaceElement>();
            return image;
        }

        /// <summary>A full-rect image that ignores the pointer.</summary>
        public static Image Fill(Transform parent, string name, Sprite sprite, Color color)
        {
            RectTransform rect = Rect(name, parent);
            Stretch(rect);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image Picture(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos,
            Vector2 size, Color color, bool preserveAspect)
        {
            RectTransform rect = Rect(name, parent);
            Place(rect, anchor, pos, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        // ---------- Text ----------

        public static Text Label(Transform parent, string name, string text, Font font, int size, Color color,
            TextAnchor alignment, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            RectTransform rect = Rect(name, parent);
            Place(rect, anchor, pos, box);
            Text label = rect.gameObject.AddComponent<Text>();
            ApplyText(label, text, font, size, color, alignment);
            return label;
        }

        public static Text Title(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 box)
        {
            Text title = Label(parent, "Title", text, UIOverhaulStyle.DisplayFont, UIOverhaulStyle.TitleSize,
                UIOverhaulStyle.Cream, TextAnchor.MiddleCenter, anchor, pos, box);
            FitDisplayText(title, 56);
            return title;
        }

        public static Text Heading(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 box,
            TextAnchor alignment)
        {
            Text heading = Label(parent, name, text, UIOverhaulStyle.DisplayFont, UIOverhaulStyle.HeadingSize,
                UIOverhaulStyle.Honey, alignment, anchor, pos, box);
            FitDisplayText(heading, 24);
            return heading;
        }

        public static Text Body(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 box,
            TextAnchor alignment)
        {
            return Label(parent, name, text, UIOverhaulStyle.BodyFont, UIOverhaulStyle.BodySize,
                UIOverhaulStyle.Cream, alignment, anchor, pos, box);
        }

        public static void ApplyText(Text label, string text, Font font, int size, Color color, TextAnchor alignment)
        {
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.resizeTextForBestFit = false;
            label.lineSpacing = 1.1f;
        }

        /// <summary>Shrinks a one-line display label to fit, never below minSize.</summary>
        public static void FitDisplayText(Text label, int minSize)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minSize;
            label.resizeTextMaxSize = label.fontSize;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>A soft dark drop shadow, for text drawn straight over the game.</summary>
        public static void AddShadow(Graphic graphic)
        {
            Shadow shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UIOverhaulStyle.TextShadow;
            shadow.effectDistance = new Vector2(2f, -2f);
        }

        // ---------- Buttons ----------

        /// <summary>An instance of UIButton.prefab (honey wax) with its own label and size.</summary>
        public Button Button(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(kit.ButtonPrefab, parent);
            go.name = name;
            var rect = (RectTransform)go.transform;
            Place(rect, anchor, pos, size);
            Record(rect);
            Record(go);

            Text label = go.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                ApplyText(label, text, UIOverhaulStyle.DisplayFont, UIOverhaulStyle.ButtonSize,
                    UISubsurfaceTools.UISubsurfacePalette.HoneyWax.Ink, TextAnchor.MiddleCenter);
                FitDisplayText(label, 18);
                Stretch(label.rectTransform, 0f);
                label.rectTransform.offsetMin = new Vector2(LabelPadding, 4f);
                label.rectTransform.offsetMax = new Vector2(-LabelPadding, -4f);
                Record(label);
                Record(label.rectTransform);
            }

            Button button = go.GetComponent<Button>();
            ClearListeners(button.onClick);
            Record(button);
            return button;
        }

        public static Text ButtonLabel(Button button)
        {
            return button.GetComponentInChildren<Text>(true);
        }

        /// <summary>Back buttons play the back sound (from GoBack) instead of the click.</summary>
        public static void MarkAsBack(Button button)
        {
            UIButtonFeedback feedback = button.GetComponent<UIButtonFeedback>();
            if (feedback != null)
            {
                feedback.playClick = false;
                Record(feedback);
            }
        }

        public static void OnClick(Button button, UnityAction action)
        {
            UnityEventTools.AddPersistentListener(button.onClick, action);
            Record(button);
        }

        public static void OnClick(Button button, UnityAction<string> action, string argument)
        {
            UnityEventTools.AddStringPersistentListener(button.onClick, action, argument);
            Record(button);
        }

        private static void ClearListeners(UnityEventBase unityEvent)
        {
            for (int i = unityEvent.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                UnityEventTools.RemovePersistentListener(unityEvent, i);
            }
        }

        // ---------- Sliders and toggles ----------

        public Slider Slider(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform root = Rect(name, parent);
            Place(root, anchor, pos, size);
            Slider slider = root.gameObject.AddComponent<Slider>();

            RectTransform track = Rect("Track", root);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.sizeDelta = new Vector2(0f, 14f);
            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.sprite = kit.SoftRect;
            trackImage.type = Image.Type.Sliced;
            trackImage.color = UIOverhaulStyle.PlumLight;

            float handleWidth = 40f;
            RectTransform fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-handleWidth, 14f);
            RectTransform fill = Rect("Fill", fillArea);
            fill.sizeDelta = new Vector2(handleWidth, 0f);
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = kit.SoftRect;
            fillImage.type = Image.Type.Sliced;
            fillImage.color = UIOverhaulStyle.Honey;
            fillImage.raycastTarget = false;

            RectTransform handleArea = Rect("Handle Slide Area", root);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(handleWidth * 0.5f, 0f);
            handleArea.offsetMax = new Vector2(-handleWidth * 0.5f, 0f);
            RectTransform handle = Rect("Handle", handleArea);
            handle.sizeDelta = new Vector2(handleWidth, 0f);
            Image handleImage = handle.gameObject.AddComponent<Image>();
            UISubsurfaceTools.UISubsurfaceSetup.StyleImage(handleImage, kit.HoneyWax);
            UISubsurfaceElement element = handle.gameObject.AddComponent<UISubsurfaceElement>();
            element.selectable = slider;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.None;
            AddInputFeedback(slider);
            return slider;
        }

        public Toggle Toggle(Transform parent, string name, Vector2 anchor, Vector2 pos)
        {
            RectTransform root = Rect(name, parent);
            Place(root, anchor, pos, new Vector2(56f, 56f));
            Image background = root.gameObject.AddComponent<Image>();
            UISubsurfaceTools.UISubsurfaceSetup.StyleImage(background, kit.HoneyWax);
            Toggle toggle = root.gameObject.AddComponent<Toggle>();
            UISubsurfaceElement element = root.gameObject.AddComponent<UISubsurfaceElement>();
            element.selectable = toggle;

            Image check = Fill(root, "Checkmark", kit.Check, UIOverhaulStyle.Plum);
            check.rectTransform.offsetMin = new Vector2(8f, 8f);
            check.rectTransform.offsetMax = new Vector2(-8f, -8f);

            toggle.targetGraphic = background;
            toggle.graphic = check;
            toggle.transition = Selectable.Transition.None;
            toggle.isOn = false;
            AddInputFeedback(toggle);
            return toggle;
        }

        /// <summary>Hover selects (as the buttons do) and selection plays the navigation sound.</summary>
        private static void AddInputFeedback(Selectable selectable)
        {
            if (selectable.GetComponent<HighlightFix>() == null)
            {
                selectable.gameObject.AddComponent<HighlightFix>();
            }
            if (selectable.GetComponent<UIButtonFeedback>() == null)
            {
                selectable.gameObject.AddComponent<UIButtonFeedback>();
            }
        }

        // ---------- Navigation ----------

        public static void SetNavigation(Selectable selectable, Selectable up, Selectable down, Selectable left,
            Selectable right)
        {
            selectable.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
                selectOnLeft = left,
                selectOnRight = right,
            };
            Record(selectable);
        }

        /// <summary>Up and down move through the list and wrap. Left and right are left free.</summary>
        public static void ChainVertical(IList<Selectable> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                Selectable up = items[(i - 1 + items.Count) % items.Count];
                Selectable down = items[(i + 1) % items.Count];
                SetNavigation(items[i], up, down, null, null);
            }
        }

        /// <summary>Left and right move through the row and wrap; up and down go to the given controls.</summary>
        public static void ChainHorizontal(IList<Selectable> items, Selectable up, Selectable down)
        {
            for (int i = 0; i < items.Count; i++)
            {
                Selectable left = items[(i - 1 + items.Count) % items.Count];
                Selectable right = items[(i + 1) % items.Count];
                SetNavigation(items[i], up, down, left, right);
            }
        }

        // ---------- Prefab instance bookkeeping ----------

        /// <summary>Changes made by script to a nested prefab instance are saved only once recorded.</summary>
        public static void Record(Object target)
        {
            if (target != null && PrefabUtility.IsPartOfPrefabInstance(target))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
        }
    }
}

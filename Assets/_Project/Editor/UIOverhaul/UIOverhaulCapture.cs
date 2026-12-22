using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UIOverhaulTools
{
    /// <summary>
    /// Renders every page of the main menu and of Level 1's UI to Screenshots/UI, over the
    /// scene's own camera view, and checks that each page with controls opens with one
    /// selected and that every button does something. Nothing is saved to the scenes.
    /// Batch: -executeMethod UIOverhaulTools.UIOverhaulCapture.CaptureFromCommandLine
    /// </summary>
    internal static class UIOverhaulCapture
    {
        private const string OutputFolder = "Screenshots/UI";
        private const int Width = 1920;
        private const int Height = 1080;

        private static readonly Vector2Int[] SweepSizes = { new Vector2Int(1280, 720), new Vector2Int(2560, 1080) };

        [MenuItem("Tools/Hivewreck UI/Capture UI Screenshots", priority = 30)]
        private static void CaptureInteractive()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            Report report = CaptureAll();
            Debug.Log("[Hivewreck UI capture]\n" + report.Text);
            EditorUtility.DisplayDialog("Hivewreck UI", report.Summary, "OK");
        }

        public static void CaptureFromCommandLine()
        {
            try
            {
                Report report = CaptureAll();
                Debug.Log("[Hivewreck UI capture]\n" + report.Text);
                EditorApplication.Exit(report.Failures.Count == 0 ? 0 : 2);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private sealed class Report
        {
            public readonly List<string> Lines = new List<string>();
            public readonly List<string> Failures = new List<string>();

            public string Text
            {
                get
                {
                    var all = new List<string>(Lines);
                    all.Add(Failures.Count == 0 ? "FOCUS CHECK: PASS" : "FOCUS CHECK: FAIL");
                    foreach (string failure in Failures)
                    {
                        all.Add("  FAIL " + failure);
                    }
                    return string.Join("\n", all);
                }
            }

            public string Summary
            {
                get { return Lines.Count + " lines, " + Failures.Count + " failures. Images in " + OutputFolder + "."; }
            }
        }

        private static Report CaptureAll()
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            Directory.CreateDirectory(UIOverhaulAssets.FullPath(OutputFolder));
            var report = new Report();
            try
            {
                CaptureScene(UIOverhaulStyle.MainMenuScene, "menu", UIOverhaulStyle.MainPage, report);
                CaptureScene(UIOverhaulStyle.LevelScenes[0], "ingame", "InGamePage", report);
                CaptureHudOnly(UIOverhaulStyle.LevelScenes[1], "level2_hud", report); // the boss health bar
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); // drop capture-only changes
                UIOverhaulBuilder.RestoreScenes(previous);
            }
            return report;
        }

        private static void CaptureScene(string scenePath, string prefix, string sweepPage, Report report)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            UIManager manager = FindInScene<UIManager>(scene);
            if (manager == null)
            {
                report.Failures.Add(scenePath + ": no UIManager");
                return;
            }
            CheckPages(manager, Path.GetFileNameWithoutExtension(scenePath), report);
            FillLiveValues(scene, manager);

            Camera sceneCamera = UIOverhaulAssets.FindSceneCamera(scene);
            for (int i = 0; i < manager.pages.Count; i++)
            {
                UIPage page = manager.pages[i];
                if (page == null)
                {
                    continue; // CheckPages already reported it
                }
                string name = prefix + "_" + i + "_" + page.name;
                report.Lines.Add(Capture(manager, sceneCamera, i, Width, Height, name));
                if (page.name == sweepPage)
                {
                    foreach (Vector2Int size in SweepSizes)
                    {
                        report.Lines.Add(Capture(manager, sceneCamera, i, size.x, size.y, name + "_" + size.x + "x" + size.y));
                    }
                }
            }
        }

        private static void CaptureHudOnly(string scenePath, string name, Report report)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            UIManager manager = FindInScene<UIManager>(scene);
            int hud = manager != null ? manager.PageIndex("InGamePage") : -1;
            if (hud < 0)
            {
                report.Failures.Add(scenePath + ": no HUD page");
                return;
            }
            FillLiveValues(scene, manager);
            foreach (HealthDisplay display in manager.pages[hud].GetComponentsInChildren<HealthDisplay>(true))
            {
                if (display.targetHealth != null)
                {
                    display.UpdateUI(); // fills the segments; the scene is discarded after capturing
                }
            }
            report.Lines.Add(Capture(manager, UIOverhaulAssets.FindSceneCamera(scene), hud, Width, Height, name));
        }

        // ---------- Checks ----------

        private static void CheckPages(UIManager manager, string where, Report report)
        {
            for (int i = 0; i < manager.pages.Count; i++)
            {
                UIPage page = manager.pages[i];
                if (page == null)
                {
                    report.Failures.Add(where + ": page " + i + " is missing");
                    continue;
                }
                string label = where + "/" + page.name;
                Selectable[] controls = page.GetComponentsInChildren<Selectable>(true);
                report.Lines.Add(label + ": " + controls.Length + " controls, default " +
                                 (page.defaultSelected != null ? page.defaultSelected.name : "none"));
                if (controls.Length > 0)
                {
                    CheckDefault(page, label, report);
                }
                foreach (Selectable control in controls)
                {
                    CheckNavigation(control, page, label, report);
                    CheckAction(control as Button, page, label, report);
                }
            }
        }

        private static void CheckDefault(UIPage page, string label, Report report)
        {
            GameObject selected = page.defaultSelected;
            if (selected == null)
            {
                report.Failures.Add(label + ": has controls but nothing is selected when it opens");
                return;
            }
            if (!selected.transform.IsChildOf(page.transform))
            {
                report.Failures.Add(label + ": default selection " + selected.name + " is on another page");
            }
            Selectable selectable = selected.GetComponent<Selectable>();
            if (selectable == null || !selectable.interactable || !selected.activeSelf)
            {
                report.Failures.Add(label + ": default selection " + selected.name + " cannot be selected");
            }
        }

        private static void CheckNavigation(Selectable control, UIPage page, string label, Report report)
        {
            Navigation navigation = control.navigation;
            if (navigation.mode != Navigation.Mode.Explicit)
            {
                return;
            }
            Selectable[] targets = { navigation.selectOnUp, navigation.selectOnDown, navigation.selectOnLeft, navigation.selectOnRight };
            foreach (Selectable target in targets)
            {
                if (target != null && !target.transform.IsChildOf(page.transform))
                {
                    report.Failures.Add(label + ": " + control.name + " navigates off the page to " + target.name);
                }
            }
        }

        /// <summary>Every button needs a saved action, except the settings page's, which SettingsScreen wires.</summary>
        private static void CheckAction(Button button, UIPage page, string label, Report report)
        {
            if (button == null)
            {
                return;
            }
            if (page.GetComponent<SettingsScreen>() != null && button.name != "BackButton")
            {
                return;
            }
            int count = button.onClick.GetPersistentEventCount();
            if (count == 0)
            {
                report.Failures.Add(label + ": button " + button.name + " does nothing");
                return;
            }
            for (int i = 0; i < count; i++)
            {
                if (button.onClick.GetPersistentTarget(i) == null || string.IsNullOrEmpty(button.onClick.GetPersistentMethodName(i)))
                {
                    report.Failures.Add(label + ": button " + button.name + " has a broken action");
                }
            }
        }

        // ---------- Edit-mode values ----------

        /// <summary>Shows real values where the scene has them (player health, the first gun, settings).</summary>
        private static void FillLiveValues(Scene scene, UIManager manager)
        {
            foreach (SettingsScreen settings in manager.GetComponentsInChildren<SettingsScreen>(true))
            {
                settings.Refresh();
            }
            foreach (LevelCard card in manager.GetComponentsInChildren<LevelCard>(true))
            {
                card.Refresh(); // lock state and best score, which OnEnable fills in play mode
            }
            GameManager game = FindInScene<GameManager>(scene);
            if (game == null || game.player == null)
            {
                return;
            }
            Health health = game.player.GetComponentInChildren<Health>();
            foreach (HealthBar bar in manager.GetComponentsInChildren<HealthBar>(true))
            {
                bar.targetHealth = health;
                bar.UpdateUI();
            }
            PlayerController controller = game.player.GetComponentInChildren<PlayerController>();
            Shooter shooter = controller != null ? controller.playerShooter : null;
            if (shooter == null || shooter.guns.Count == 0 || shooter.guns[0] == null)
            {
                return;
            }
            Gun gun = shooter.guns[0];
            foreach (WeaponDisplay display in manager.GetComponentsInChildren<WeaponDisplay>(true))
            {
                if (display.gunDisplayImage != null && gun.weaponImage != null)
                {
                    display.gunDisplayImage.texture = gun.weaponImage.texture;
                }
                if (display.ammoPackDisplayImage != null && gun.ammoImage != null)
                {
                    display.ammoPackDisplayImage.texture = gun.ammoImage.texture;
                }
                if (display.ammoText != null)
                {
                    display.ammoText.text = gun.useAmmo ? "30" : "";
                }
            }
        }

        // ---------- Rendering ----------

        private static string Capture(UIManager manager, Camera sceneCamera, int pageIndex, int width, int height, string name)
        {
            manager.SetActiveAllPages(false);
            manager.pages[pageIndex].gameObject.SetActive(true);

            Canvas canvas = manager.GetComponent<Canvas>();
            CanvasScaler scaler = manager.GetComponent<CanvasScaler>();
            var sceneImage = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var final = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            GameObject background = null;
            var cameraObject = new GameObject("CaptureCamera");
            RenderMode oldMode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float oldPlane = canvas.planeDistance;
            bool scalerWasEnabled = scaler != null && scaler.enabled;
            RenderTexture previousActive = RenderTexture.active;
            try
            {
                if (sceneCamera != null)
                {
                    RenderTexture previousTarget = sceneCamera.targetTexture;
                    sceneCamera.targetTexture = sceneImage;
                    sceneCamera.Render();
                    sceneCamera.targetTexture = previousTarget;
                }
                background = BackgroundImage(canvas, sceneImage);

                Camera camera = cameraObject.AddComponent<Camera>();
                cameraObject.transform.position = new Vector3(0f, -10000f, 0f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.orthographic = true;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 50f;
                camera.cullingMask = ~0;
                camera.targetTexture = final;

                if (scaler != null)
                {
                    scaler.enabled = false;
                }
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
                canvas.scaleFactor = ScaleFor(width, height);
                Canvas.ForceUpdateCanvases();
                camera.Render();

                RenderTexture.active = final;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                string path = OutputFolder + "/" + name + ".png";
                File.WriteAllBytes(UIOverhaulAssets.FullPath(path), image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
                return "Captured " + path;
            }
            finally
            {
                RenderTexture.active = previousActive;
                canvas.renderMode = oldMode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldPlane;
                if (scaler != null)
                {
                    scaler.enabled = scalerWasEnabled;
                }
                if (background != null)
                {
                    UnityEngine.Object.DestroyImmediate(background);
                }
                UnityEngine.Object.DestroyImmediate(cameraObject);
                sceneImage.Release();
                final.Release();
                UnityEngine.Object.DestroyImmediate(sceneImage);
                UnityEngine.Object.DestroyImmediate(final);
            }
        }

        /// <summary>The scene camera's view as the canvas's back-most layer.</summary>
        private static GameObject BackgroundImage(Canvas canvas, Texture texture)
        {
            RectTransform rect = UIFactory.Rect("CaptureBackground", canvas.transform);
            rect.SetAsFirstSibling();
            UIFactory.Stretch(rect);
            RawImage raw = rect.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            return rect.gameObject;
        }

        /// <summary>The CanvasScaler's factor for this size: 1920 x 1080 reference, match 0.5.</summary>
        private static float ScaleFor(int width, int height)
        {
            float logWidth = Mathf.Log(width / UIOverhaulStyle.ReferenceResolution.x, 2f);
            float logHeight = Mathf.Log(height / UIOverhaulStyle.ReferenceResolution.y, 2f);
            return Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, UIOverhaulStyle.MatchWidthOrHeight));
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
    }
}

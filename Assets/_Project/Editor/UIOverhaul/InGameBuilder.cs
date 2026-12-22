using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UIOverhaulTools
{
    /// <summary>
    /// Builds the in-game UI inside UIManagerInGame.prefab. Page order is fixed:
    /// 0 Pause, 1 Victory, 2 Defeat, 3 HUD (default), 4 Settings.
    /// </summary>
    internal static class InGameBuilder
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private const int LifePipCount = 5;

        public static string Build(UIFactory factory, GameObject root)
        {
            UIManager manager = root.GetComponent<UIManager>();
            if (manager == null)
            {
                throw new System.InvalidOperationException(UIOverhaulStyle.InGamePrefab + " has no UIManager on its root.");
            }
            UIOverhaulBuilder.ClearChildren(root.transform);
            UIOverhaulBuilder.ConfigureCanvas(root);

            PauseBackdrop backdrop;
            var pages = new List<UIPage>
            {
                BuildPause(factory, root.transform, manager, out backdrop),
                BuildResults(factory, root.transform, manager, true),
                BuildResults(factory, root.transform, manager, false),
                BuildHud(factory, root.transform),
                SettingsBuilder.Build(factory, root.transform, manager, "Esc / B   Back"),
            };
            manager.pages = pages;
            manager.defaultPage = UIOverhaulStyle.HudIndex;
            manager.currentPage = UIOverhaulStyle.HudIndex;
            manager.pausePageIndex = UIOverhaulStyle.PauseIndex;
            manager.allowPause = true;
            manager.pauseBackdrop = backdrop;
            UIOverhaulBuilder.ShowOnly(pages, UIOverhaulStyle.HudIndex);
            return "In-game UI built: " + pages.Count + " pages in " + UIOverhaulStyle.InGamePrefab;
        }

        // ---------- Pause ----------

        private static UIPage BuildPause(UIFactory factory, Transform root, UIManager manager, out PauseBackdrop backdrop)
        {
            UIPage page = factory.Page(root, "PausePage");
            RectTransform backdropRect = UIFactory.Rect("Backdrop", page.transform);
            UIFactory.Stretch(backdropRect);
            RawImage frame = backdropRect.gameObject.AddComponent<RawImage>();
            frame.raycastTarget = false;
            frame.enabled = false; // PauseBackdrop shows it once a frame is captured
            backdrop = backdropRect.gameObject.AddComponent<PauseBackdrop>();
            UIFactory.Fill(page.transform, "Dim", null, UIOverhaulStyle.Dim);

            Image panel = factory.Panel(page.transform, "Panel", Center, Vector2.zero, new Vector2(620f, 680f));
            Transform p = panel.transform;
            UIFactory.Title(p, "PAUSED", TopCenter, new Vector2(0f, -40f), new Vector2(500f, 84f));

            var buttons = new List<Selectable>();
            float y = -160f;
            Button resume = ColumnButton(factory, p, "ResumeButton", "RESUME", ref y);
            UIFactory.OnClick(resume, manager.ResumeGame);
            buttons.Add(resume);
            Button settings = ColumnButton(factory, p, "SettingsButton", "SETTINGS", ref y);
            UIFactory.OnClick(settings, manager.GoToPageByName, UIOverhaulStyle.SettingsPage);
            buttons.Add(settings);
            Button restart = ColumnButton(factory, p, "RestartButton", "RESTART", ref y);
            UIFactory.OnClick(restart, manager.RestartLevel);
            buttons.Add(restart);
            Button menu = ColumnButton(factory, p, "MainMenuButton", "MAIN MENU", ref y);
            UIFactory.OnClick(menu, manager.LoadMainMenu);
            buttons.Add(menu);
            Button quit = ColumnButton(factory, p, "QuitButton", "QUIT", ref y);
            UIFactory.OnClick(quit, manager.QuitGame);
            buttons.Add(quit);
            UIFactory.ChainVertical(buttons);

            SettingsBuilder.HintText(p, "Esc / Start   Resume");
            page.defaultSelected = resume.gameObject;
            return page;
        }

        private static Button ColumnButton(UIFactory factory, Transform panel, string name, string label, ref float y)
        {
            Button button = factory.Button(panel, name, label, TopCenter, new Vector2(0f, y), UIOverhaulStyle.ButtonSizeLarge);
            y -= UIOverhaulStyle.ButtonSizeLarge.y + UIOverhaulStyle.ButtonSpacing;
            return button;
        }

        // ---------- Results ----------

        private static UIPage BuildResults(UIFactory factory, Transform root, UIManager manager, bool victory)
        {
            UIPage page = factory.Page(root, victory ? "VictoryPage" : "LosePage");
            UIFactory.Fill(page.transform, "Dim", null, UIOverhaulStyle.Dim);
            Image panel = factory.Panel(page.transform, "Panel", Center, Vector2.zero, new Vector2(1080f, 560f));
            Transform p = panel.transform;

            UIFactory.Title(p, victory ? "HIVE CLEARED" : "WRECKED", TopCenter, new Vector2(0f, -40f), new Vector2(900f, 84f));
            UIFactory.Body(p, "Subtitle", victory ? "Level complete. The gate is open." : "The hive got you this time.",
                TopCenter, new Vector2(0f, -128f), new Vector2(900f, 40f), TextAnchor.MiddleCenter);

            ResultsPanel results = page.gameObject.AddComponent<ResultsPanel>();
            results.victory = victory;
            results.scoreValue = Stat(p, "SCORE", "0", -360f);
            results.bestValue = Stat(p, "BEST", "-", -120f);
            results.killsValue = Stat(p, "KILLS", "0", 120f);
            results.timeValue = Stat(p, "TIME", "00:00", 360f);

            if (victory)
            {
                results.newBestTag = NewBestTag(factory, p).gameObject;
                results.newBestTag.SetActive(false);
            }

            var buttons = new List<Selectable>();
            if (victory)
            {
                Button next = factory.Button(p, "NextLevelButton", "NEXT LEVEL", BottomCenter, new Vector2(-330f, 70f), new Vector2(310f, 64f));
                UIFactory.OnClick(next, manager.LoadNextLevel);
                results.nextLevelLabel = UIFactory.ButtonLabel(next);
                buttons.Add(next);
                Button restart = factory.Button(p, "RestartButton", "RESTART", BottomCenter, new Vector2(0f, 70f), new Vector2(310f, 64f));
                UIFactory.OnClick(restart, manager.RestartLevel);
                buttons.Add(restart);
                Button menu = factory.Button(p, "MainMenuButton", "MAIN MENU", BottomCenter, new Vector2(330f, 70f), new Vector2(310f, 64f));
                UIFactory.OnClick(menu, manager.LoadMainMenu);
                buttons.Add(menu);
            }
            else
            {
                Button retry = factory.Button(p, "RetryButton", "RETRY", BottomCenter, new Vector2(-170f, 70f), UIOverhaulStyle.ButtonSizeSmall);
                UIFactory.OnClick(retry, manager.RestartLevel);
                buttons.Add(retry);
                Button menu = factory.Button(p, "MainMenuButton", "MAIN MENU", BottomCenter, new Vector2(170f, 70f), UIOverhaulStyle.ButtonSizeSmall);
                UIFactory.OnClick(menu, manager.LoadMainMenu);
                buttons.Add(menu);
            }
            UIFactory.ChainHorizontal(buttons, null, null);
            page.defaultSelected = buttons[0].gameObject;
            return page;
        }

        /// <summary>A caption above a large value; returns the value text.</summary>
        private static Text Stat(Transform panel, string caption, string placeholder, float x)
        {
            Text label = UIFactory.Label(panel, caption + " Caption", caption, UIOverhaulStyle.DisplayFont,
                UIOverhaulStyle.SmallSize, UIOverhaulStyle.Honey, TextAnchor.MiddleCenter, Center,
                new Vector2(x, 40f), new Vector2(220f, 40f));
            UIFactory.FitDisplayText(label, 20);
            Text value = UIFactory.Label(panel, caption + " Value", placeholder, UIOverhaulStyle.DisplayFont,
                UIOverhaulStyle.StatValueSize, UIOverhaulStyle.Cream, TextAnchor.MiddleCenter, Center,
                new Vector2(x, -24f), new Vector2(230f, 70f));
            UIFactory.FitDisplayText(value, 28);
            return value;
        }

        private static RectTransform NewBestTag(UIFactory factory, Transform panel)
        {
            Image pill = UIFactory.Picture(panel, "NewBestTag", factory.Kit.SoftRect, Center, new Vector2(-120f, -100f),
                new Vector2(210f, 44f), UIOverhaulStyle.Honey, false);
            Text text = UIFactory.Label(pill.transform, "Label", "NEW BEST", UIOverhaulStyle.DisplayFont,
                UIOverhaulStyle.SmallSize, UIOverhaulStyle.Plum, TextAnchor.MiddleCenter, Center, Vector2.zero,
                new Vector2(200f, 40f));
            UIFactory.FitDisplayText(text, 18);
            return pill.rectTransform;
        }

        // ---------- HUD ----------

        private static UIPage BuildHud(UIFactory factory, Transform root)
        {
            UIPage page = factory.Page(root, "InGamePage");
            page.GetComponent<UIScreenTransition>().duration = 0f; // the HUD returns instantly on resume
            Transform p = page.transform;

            Image vignette = UIFactory.Fill(p, "DamageVignette", factory.Kit.Vignette, UIOverhaulStyle.Coral);
            Color clear = UIOverhaulStyle.Coral;
            clear.a = 0f;
            vignette.color = clear;
            vignette.gameObject.AddComponent<DamageVignette>();

            Image reticle = UIFactory.Picture(p, "Reticle", factory.Kit.Crosshair, Center, Vector2.zero,
                new Vector2(44f, 44f), UIOverhaulStyle.Cream, true);
            UIFactory.AddShadow(reticle);

            BuildHealthPlate(factory, p);
            BuildWeaponPlate(factory, p);
            BuildScorePlate(factory, p);

            Image hintBack = UIFactory.Picture(p, "PauseHintBack", factory.Kit.SoftRect, TopRight, new Vector2(-40f, -40f),
                new Vector2(300f, 48f), new Color(0.07f, 0.04f, 0.09f, 0.6f), false);
            UIFactory.Label(hintBack.transform, "PauseHint", "Esc / Start   Pause", UIOverhaulStyle.BodyFont,
                UIOverhaulStyle.SmallSize, UIOverhaulStyle.Cream, TextAnchor.MiddleCenter, Center, Vector2.zero,
                new Vector2(290f, 44f));
            page.defaultSelected = null;
            return page;
        }

        private static void BuildHealthPlate(UIFactory factory, Transform hud)
        {
            Image plate = factory.Panel(hud, "HealthPlate", BottomLeft, new Vector2(40f, 40f), new Vector2(460f, 180f));
            plate.raycastTarget = false;
            Transform p = plate.transform;

            RectTransform ring = UIFactory.Rect("Ring", p);
            UIFactory.Place(ring, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(140f, 140f));
            UIFactory.Fill(ring, "RingBack", factory.Kit.Ring, UIOverhaulStyle.PlumLight);
            Image fill = UIFactory.Fill(ring, "RingFill", factory.Kit.Ring, UIOverhaulStyle.Honey);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 1f;
            Text value = UIFactory.Label(ring, "Value", "10", UIOverhaulStyle.DisplayFont, 40, UIOverhaulStyle.Cream,
                TextAnchor.MiddleCenter, Center, Vector2.zero, new Vector2(120f, 60f));
            UIFactory.FitDisplayText(value, 24);

            Caption(p, "HEALTH", TopLeft, new Vector2(184f, -20f));
            Caption(p, "LIVES", TopLeft, new Vector2(184f, -78f));

            var pips = new Image[LifePipCount];
            for (int i = 0; i < LifePipCount; i++)
            {
                pips[i] = UIFactory.Picture(p, "Life " + (i + 1), factory.Kit.Pip, BottomLeft,
                    new Vector2(184f + i * 42f, 26f), new Vector2(36f, 36f), UIOverhaulStyle.Honey, true);
            }
            Text extra = UIFactory.Label(p, "ExtraLives", "+0", UIOverhaulStyle.BodyFont, UIOverhaulStyle.BodySize,
                UIOverhaulStyle.Cream, TextAnchor.MiddleLeft, BottomLeft, new Vector2(184f + LifePipCount * 42f, 24f),
                new Vector2(60f, 40f));
            extra.gameObject.SetActive(false);

            HealthBar bar = plate.gameObject.AddComponent<HealthBar>();
            bar.fill = fill;
            bar.valueText = value;
            bar.lifePips = pips;
            bar.extraLivesText = extra;
            bar.pulseTarget = ring;
            bar.healthyColor = UIOverhaulStyle.Honey;
            bar.lowColor = UIOverhaulStyle.Coral;
        }

        private static void BuildWeaponPlate(UIFactory factory, Transform hud)
        {
            Image plate = factory.Panel(hud, "WeaponPlate", BottomRight, new Vector2(-40f, 40f), new Vector2(460f, 180f));
            plate.raycastTarget = false;
            Transform p = plate.transform;

            RectTransform gunRect = UIFactory.Rect("Weapon", p);
            UIFactory.Place(gunRect, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(240f, 130f));
            RawImage gun = gunRect.gameObject.AddComponent<RawImage>();
            gun.raycastTarget = false;

            RectTransform ammoRect = UIFactory.Rect("AmmoPack", p);
            UIFactory.Place(ammoRect, TopRight, new Vector2(-28f, -22f), new Vector2(56f, 56f));
            RawImage ammoPack = ammoRect.gameObject.AddComponent<RawImage>();
            ammoPack.raycastTarget = false;

            Text ammo = UIFactory.Label(p, "Ammo", "", UIOverhaulStyle.DisplayFont, 46, UIOverhaulStyle.Cream,
                TextAnchor.MiddleRight, BottomRight, new Vector2(-28f, 20f), new Vector2(160f, 70f));
            UIFactory.FitDisplayText(ammo, 24);

            WeaponDisplay display = plate.gameObject.AddComponent<WeaponDisplay>();
            display.ammoText = ammo;
            display.gunDisplayImage = gun;
            display.ammoPackDisplayImage = ammoPack;
        }

        private static void BuildScorePlate(UIFactory factory, Transform hud)
        {
            Image plate = factory.Panel(hud, "ScorePlate", TopLeft, new Vector2(40f, -40f), new Vector2(380f, 170f));
            plate.raycastTarget = false;
            Transform p = plate.transform;

            Caption(p, "SCORE", TopLeft, new Vector2(28f, -22f));
            Text score = UIFactory.Label(p, "Score", "0", UIOverhaulStyle.DisplayFont, 44, UIOverhaulStyle.Cream,
                TextAnchor.MiddleLeft, TopLeft, new Vector2(28f, -60f), new Vector2(330f, 58f));
            UIFactory.FitDisplayText(score, 24);
            ScoreDisplay scoreDisplay = score.gameObject.AddComponent<ScoreDisplay>();
            scoreDisplay.displayText = score;
            scoreDisplay.prefix = "";

            Text best = UIFactory.Label(p, "Best", "Best   0", UIOverhaulStyle.BodyFont, UIOverhaulStyle.SmallSize,
                UIOverhaulStyle.CreamMuted, TextAnchor.MiddleLeft, BottomLeft, new Vector2(28f, 16f), new Vector2(330f, 34f));
            HighScoreDisplay highScore = best.gameObject.AddComponent<HighScoreDisplay>();
            highScore.displayText = best;
            highScore.prefix = "Best   ";
        }

        private static void Caption(Transform parent, string text, Vector2 anchor, Vector2 pos)
        {
            Text caption = UIFactory.Label(parent, text + " Caption", text, UIOverhaulStyle.DisplayFont,
                UIOverhaulStyle.SmallSize, UIOverhaulStyle.Honey, TextAnchor.MiddleLeft, anchor, pos, new Vector2(240f, 36f));
            UIFactory.FitDisplayText(caption, 20);
        }
    }
}

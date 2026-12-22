using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace UIOverhaulTools
{
    /// <summary>
    /// Builds the main menu inside UIManagerMainMenu.prefab: Main, Level Select, Settings,
    /// How to Play and Credits. The 3D menu scene stays visible on the right; a scrim on the
    /// left keeps the logo and buttons readable.
    /// </summary>
    internal static class MainMenuBuilder
    {
        private const string BackHint = "Esc / B   Back";
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

        public static string Build(UIFactory factory, GameObject root)
        {
            UIManager manager = root.GetComponent<UIManager>();
            if (manager == null)
            {
                throw new System.InvalidOperationException(UIOverhaulStyle.MainMenuPrefab + " has no UIManager on its root.");
            }
            UIOverhaulBuilder.ClearChildren(root.transform);
            UIOverhaulBuilder.ConfigureCanvas(root);

            Image scrim = UIFactory.Fill(root.transform, "Scrim", factory.Kit.Scrim, new Color(0.06f, 0.03f, 0.08f, 1f));
            scrim.rectTransform.anchorMax = new Vector2(0.62f, 1f);

            var pages = new List<UIPage>
            {
                BuildMain(factory, root.transform, manager),
                BuildLevelSelect(factory, root.transform, manager),
                SettingsBuilder.Build(factory, root.transform, manager, BackHint),
                BuildHowToPlay(factory, root.transform, manager),
                BuildCredits(factory, root.transform, manager),
            };
            manager.pages = pages;
            manager.defaultPage = 0;
            manager.currentPage = 0;
            manager.pausePageIndex = 0;
            manager.allowPause = false;
            manager.pauseBackdrop = null;
            manager.firstLevelScene = Path.GetFileNameWithoutExtension(UIOverhaulStyle.LevelScenes[0]);
            UIOverhaulBuilder.ShowOnly(pages, 0);
            return "Main menu built: " + pages.Count + " pages in " + UIOverhaulStyle.MainMenuPrefab;
        }

        // ---------- Main ----------

        private static UIPage BuildMain(UIFactory factory, Transform root, UIManager manager)
        {
            UIPage page = factory.Page(root, UIOverhaulStyle.MainPage);
            Transform p = page.transform;
            const float left = 130f;

            UIFactory.Picture(p, "Logo", factory.Kit.Logo, TopLeft, new Vector2(left - 20f, -70f),
                new Vector2(780f, 188f), Color.white, true);
            Text tagline = UIFactory.Body(p, "Tagline", "Clear the hive. Get out alive.", TopLeft,
                new Vector2(left, -272f), new Vector2(760f, 40f), TextAnchor.MiddleLeft);
            UIFactory.AddShadow(tagline);

            var buttons = new List<Selectable>();
            float y = -350f;
            Button newGame = MenuButton(factory, p, "NewGameButton", "NEW GAME", left, ref y);
            UIFactory.OnClick(newGame, manager.StartNewGame);
            buttons.Add(newGame);
            buttons.Add(PageButton(factory, p, manager, "LevelSelectButton", "LEVEL SELECT", UIOverhaulStyle.LevelSelectPage, left, ref y));
            buttons.Add(PageButton(factory, p, manager, "SettingsButton", "SETTINGS", UIOverhaulStyle.SettingsPage, left, ref y));
            buttons.Add(PageButton(factory, p, manager, "HowToPlayButton", "HOW TO PLAY", UIOverhaulStyle.HowToPlayPage, left, ref y));
            buttons.Add(PageButton(factory, p, manager, "CreditsButton", "CREDITS", UIOverhaulStyle.CreditsPage, left, ref y));
            Button quit = MenuButton(factory, p, "QuitButton", "QUIT", left, ref y);
            UIFactory.OnClick(quit, manager.QuitGame);
            buttons.Add(quit);
            UIFactory.ChainVertical(buttons);
            page.defaultSelected = newGame.gameObject;

            Vector2 bottomLeft = Vector2.zero;
            Text best = UIFactory.Label(p, "BestScore", "Best score   0", UIOverhaulStyle.BodyFont, UIOverhaulStyle.SmallSize,
                UIOverhaulStyle.Cream, TextAnchor.MiddleLeft, bottomLeft, new Vector2(left, 84f), new Vector2(700f, 36f));
            UIFactory.AddShadow(best);
            HighScoreDisplay highScore = best.gameObject.AddComponent<HighScoreDisplay>();
            highScore.displayText = best;
            highScore.prefix = "Best score   ";

            Text course = UIFactory.Label(p, "Course", "Game Development (AIC 377)  ·  Bahria University",
                UIOverhaulStyle.BodyFont, UIOverhaulStyle.SmallSize, UIOverhaulStyle.CreamMuted, TextAnchor.MiddleLeft,
                bottomLeft, new Vector2(left, 44f), new Vector2(900f, 36f));
            UIFactory.AddShadow(course);
            return page;
        }

        private static Button MenuButton(UIFactory factory, Transform page, string name, string label, float x, ref float y)
        {
            Button button = factory.Button(page, name, label, TopLeft, new Vector2(x, y), UIOverhaulStyle.ButtonSizeLarge);
            y -= UIOverhaulStyle.ButtonSizeLarge.y + UIOverhaulStyle.ButtonSpacing;
            return button;
        }

        private static Button PageButton(UIFactory factory, Transform page, UIManager manager, string name, string label,
            string target, float x, ref float y)
        {
            Button button = MenuButton(factory, page, name, label, x, ref y);
            UIFactory.OnClick(button, manager.GoToPageByName, target);
            return button;
        }

        // ---------- Sub-page frame ----------

        /// <summary>A dimmed page with a centred panel, a title, a Back button and the Back hint.</summary>
        private static Transform SubPage(UIFactory factory, Transform root, UIManager manager, string name, string title,
            Vector2 size, out UIPage page, out Button back)
        {
            page = factory.Page(root, name);
            UIFactory.Fill(page.transform, "Dim", null, UIOverhaulStyle.Dim);
            Image panel = factory.Panel(page.transform, "Panel", Center, Vector2.zero, size);
            UIFactory.Title(panel.transform, title, TopCenter, new Vector2(0f, -40f), new Vector2(size.x - 160f, 84f));
            back = factory.Button(panel.transform, "BackButton", "BACK", BottomCenter, new Vector2(0f, 70f),
                UIOverhaulStyle.ButtonSizeSmall);
            UIFactory.OnClick(back, manager.GoBackFromButton);
            UIFactory.MarkAsBack(back);
            SettingsBuilder.HintText(panel.transform, BackHint);
            return panel.transform;
        }

        // ---------- Level select ----------

        private static UIPage BuildLevelSelect(UIFactory factory, Transform root, UIManager manager)
        {
            UIPage page;
            Button back;
            Transform panel = SubPage(factory, root, manager, UIOverhaulStyle.LevelSelectPage, "LEVEL SELECT",
                new Vector2(1240f, 720f), out page, out back);

            var cards = new List<Selectable>();
            string[] scenes = UIOverhaulStyle.LevelScenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                float x = (i - (scenes.Length - 1) * 0.5f) * 380f;
                Sprite thumbnail = factory.Kit.LevelThumbnails != null && i < factory.Kit.LevelThumbnails.Length
                    ? factory.Kit.LevelThumbnails[i]
                    : null;
                Button card = LevelCardButton(factory, panel, Path.GetFileNameWithoutExtension(scenes[i]), i + 1, thumbnail,
                    new Vector2(x, 15f));
                LevelCard levelCard = card.GetComponent<LevelCard>();
                string required = LevelProgress.RequiredScene(scenes, i);
                levelCard.requiredScene = required != null ? Path.GetFileNameWithoutExtension(required) : "";
                levelCard.requiredLabel = required != null ? "Level " + i : "";
                levelCard.lockOverlay = required != null ? LockOverlay(factory, card.transform).gameObject : null;
                cards.Add(card);
            }
            UIFactory.ChainHorizontal(cards, back, back);
            UIFactory.SetNavigation(back, cards[0], cards[0], null, null);
            page.defaultSelected = cards[0].gameObject;
            return page;
        }

        private static Button LevelCardButton(UIFactory factory, Transform panel, string sceneName, int number,
            Sprite thumbnail, Vector2 pos)
        {
            Button card = factory.Button(panel, "Card " + sceneName, "LEVEL " + number, Center, pos, new Vector2(340f, 370f));
            Text label = UIFactory.ButtonLabel(card);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.offsetMin = new Vector2(16f, 92f);
            labelRect.offsetMax = new Vector2(-16f, 150f);
            label.fontSize = 34;
            label.resizeTextMaxSize = 34;
            UIFactory.Record(label);
            UIFactory.Record(labelRect);

            Color frame = thumbnail != null ? Color.white : UIOverhaulStyle.PlumLight;
            Image picture = UIFactory.Picture(card.transform, "Thumbnail", thumbnail != null ? thumbnail : factory.Kit.SoftRect,
                TopCenter, new Vector2(0f, -22f), new Vector2(300f, 169f), frame, false);
            picture.preserveAspect = false;

            Text best = UIFactory.Label(card.transform, "Best", "Not cleared yet", UIOverhaulStyle.BodyFont,
                UIOverhaulStyle.SmallSize, UISubsurfaceTools.UISubsurfacePalette.HoneyWax.Ink, TextAnchor.MiddleCenter,
                BottomCenter, new Vector2(0f, 40f), new Vector2(300f, 40f));

            LevelCard levelCard = card.gameObject.AddComponent<LevelCard>();
            levelCard.sceneName = sceneName;
            levelCard.bestText = best;
            UIFactory.OnClick(card, levelCard.Play);
            return card;
        }

        /// <summary>A plum veil over the thumbnail with a padlock, shown while the level is locked.</summary>
        private static RectTransform LockOverlay(UIFactory factory, Transform card)
        {
            Image veil = UIFactory.Picture(card, "Lock", factory.Kit.SoftRect, TopCenter, new Vector2(0f, -22f),
                new Vector2(300f, 169f), new Color(UIOverhaulStyle.Plum.r, UIOverhaulStyle.Plum.g, UIOverhaulStyle.Plum.b, 0.78f), false);
            UIFactory.Picture(veil.transform, "Padlock", factory.Kit.Lock, Center, Vector2.zero,
                new Vector2(84f, 84f), UIOverhaulStyle.Cream, false);
            veil.gameObject.SetActive(false); // LevelCard shows it when the level is locked
            return veil.rectTransform;
        }

        // ---------- How to play ----------

        private static readonly string[][] ControlRows =
        {
            new[] { "Move", "W  A  S  D", "Left stick" },
            new[] { "Look", "Mouse", "Right stick" },
            new[] { "Fire", "Left mouse button", "Right trigger" },
            new[] { "Jump", "Space", "A / Cross" },
            new[] { "Switch weapon", "1  /  2", "RB  /  LB" },
            new[] { "Cycle weapons", "Mouse wheel", "-" },
            new[] { "Pause", "Esc", "Start" },
            new[] { "Back (menus)", "Esc", "B / Circle" },
        };

        private const string Objective =
            "Fight your way through the hive. Collect the keys to open the locked gates, then reach the " +
            "maze gate to clear the level.\n\nHealth and lives carry over to the next level. Lose every " +
            "life and you can retry the level.";

        private static UIPage BuildHowToPlay(UIFactory factory, Transform root, UIManager manager)
        {
            UIPage page;
            Button back;
            Transform panel = SubPage(factory, root, manager, UIOverhaulStyle.HowToPlayPage, "HOW TO PLAY",
                new Vector2(1440f, 860f), out page, out back);

            float[] columns = { 70f, 340f, 690f };
            float[] widths = { 260f, 340f, 260f };
            string[] headers = { "ACTION", "KEYBOARD", "GAMEPAD" };
            float y = -150f;
            for (int c = 0; c < headers.Length; c++)
            {
                Text header = UIFactory.Label(panel, headers[c] + " Header", headers[c], UIOverhaulStyle.DisplayFont,
                    UIOverhaulStyle.SmallSize, UIOverhaulStyle.Honey, TextAnchor.MiddleLeft, TopLeft,
                    new Vector2(columns[c], y), new Vector2(widths[c], 40f));
                UIFactory.FitDisplayText(header, 20);
            }
            y -= 56f;
            foreach (string[] row in ControlRows)
            {
                for (int c = 0; c < row.Length; c++)
                {
                    UIFactory.Body(panel, row[0] + " " + headers[c], row[c], TopLeft, new Vector2(columns[c], y),
                        new Vector2(widths[c], 46f), TextAnchor.MiddleLeft);
                }
                y -= 52f;
            }

            const float objectiveX = 1010f;
            UIFactory.Heading(panel, "ObjectiveHeading", "OBJECTIVE", TopLeft, new Vector2(objectiveX, -150f),
                new Vector2(380f, 44f), TextAnchor.MiddleLeft);
            UIFactory.Body(panel, "Objective", Objective, TopLeft, new Vector2(objectiveX, -210f), new Vector2(370f, 440f),
                TextAnchor.UpperLeft);

            UIFactory.SetNavigation(back, null, null, null, null);
            page.defaultSelected = back.gameObject;
            return page;
        }

        // ---------- Credits ----------

        private static UIPage BuildCredits(UIFactory factory, Transform root, UIManager manager)
        {
            UIPage page;
            Button back;
            Transform panel = SubPage(factory, root, manager, UIOverhaulStyle.CreditsPage, "CREDITS",
                new Vector2(1040f, 880f), out page, out back);

            float y = -150f;
            CreditsHeading(panel, "TEAM", ref y);
            CreditsLine(panel, "Mustafa Waheed  -  project lead, core developer", ref y);
            CreditsLine(panel, "Abdullah Khan", ref y);
            CreditsLine(panel, "Ammar Sultan", ref y);
            y -= 18f;
            CreditsHeading(panel, "COURSE", ref y);
            CreditsLine(panel, "Game Development (AIC 377)", ref y);
            CreditsLine(panel, "Bahria University", ref y);
            y -= 18f;
            CreditsHeading(panel, "ALSO", ref y);
            CreditsLine(panel, "Fonts: Fredoka and Nunito (SIL Open Font License)", ref y);
            CreditsLine(panel, "Models: Kenney blasters, Quaternius creatures (CC0)", ref y);
            CreditsLine(panel, "Made with Unity", ref y);

            UIFactory.SetNavigation(back, null, null, null, null);
            page.defaultSelected = back.gameObject;
            return page;
        }

        private static void CreditsHeading(Transform panel, string text, ref float y)
        {
            UIFactory.Heading(panel, text + " Heading", text, TopCenter, new Vector2(0f, y), new Vector2(800f, 44f),
                TextAnchor.MiddleCenter);
            y -= 52f;
        }

        private static void CreditsLine(Transform panel, string text, ref float y)
        {
            UIFactory.Body(panel, text, text, TopCenter, new Vector2(0f, y), new Vector2(880f, 40f), TextAnchor.MiddleCenter);
            y -= 44f;
        }
    }
}

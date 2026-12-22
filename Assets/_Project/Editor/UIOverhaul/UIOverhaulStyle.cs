using UnityEditor;
using UnityEngine;

namespace UIOverhaulTools
{
    /// <summary>
    /// Every path, colour and size the UI builder uses. Text sizes are canvas units at the
    /// 1920 x 1080 reference resolution: body text at least 24, titles at least 56.
    /// </summary>
    internal static class UIOverhaulStyle
    {
        // ---------- Assets ----------
        public const string MainMenuPrefab = "Assets/_Project/Content/Prefabs/UI/UIManagerMainMenu.prefab";
        public const string InGamePrefab = "Assets/_Project/Content/Prefabs/UI/UIManagerInGame.prefab";
        public const string LevelManagementPrefab = "Assets/_Project/Content/Prefabs/Utility/LevelManagementAssests.prefab";
        public const string BossBarPrefab = "Assets/_Project/Content/Prefabs/UI/Boss/BossHealthBar.prefab";
        public static readonly string[] MusicPrefabs =
        {
            "Assets/_Project/Content/Prefabs/Music/MenuMusic.prefab",
            "Assets/_Project/Content/Prefabs/Music/Music.prefab",
        };

        public const string MainMenuScene = "Assets/_Project/Content/Scenes/MainMenu.unity";
        public static readonly string[] LevelScenes =
        {
            "Assets/_Project/Content/Scenes/Level1.unity",
            "Assets/_Project/Content/Scenes/Level2.unity",
            "Assets/_Project/Content/Scenes/Level3.unity",
        };

        public const string DisplayFontPath = "Assets/_Project/Content/Art/UI/Fonts/Fredoka-SemiBold.ttf";
        public const string BodyFontPath = "Assets/_Project/Content/Art/UI/Fonts/Nunito-Bold.ttf";
        public const string LogoPath = "Assets/_Project/Content/Art/UI/Logo/Hivewreck_Logo.png";
        public const string CrosshairPath = "Assets/_Project/Content/Art/UI/crosshair.png";
        public const string GeneratedArtFolder = "Assets/_Project/Content/Art/UI/Generated";
        public const string LevelCardFolder = "Assets/_Project/Content/Art/UI/LevelCards";
        public const string BackupFolder = "_StyleBackup/UIOverhaul";

        // ---------- Page names (UIManager.GoToPageByName uses these) ----------
        public const string MainPage = "MainPage";
        public const string LevelSelectPage = "LevelSelectPage";
        public const string SettingsPage = "SettingsPage";
        public const string HowToPlayPage = "HowToPlayPage";
        public const string CreditsPage = "CreditsPage";

        // In-game page order. GameManager.prefab uses 1 for victory and 2 for game over.
        public const int PauseIndex = 0;
        public const int VictoryIndex = 1;
        public const int DefeatIndex = 2;
        public const int HudIndex = 3;
        public const int InGameSettingsIndex = 4;

        // ---------- Canvas ----------
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        // Scale by height: the menus stack vertically, so the full 1080 units of height are kept at
        // every aspect ratio and wider screens only gain width. At 0.5 a 21:9 screen lost about 14 %
        // of the height and the main menu's footer ran into the Quit button. The narrowest common
        // screen, 4:3, still gives 1440 units of width, enough for the 1240-wide level select.
        public const float MatchWidthOrHeight = 1f;

        // ---------- Colours ----------
        public static readonly Color Cream = Hex("#FFF3D6");
        public static readonly Color CreamMuted = Hex("#E6D3B8");
        public static readonly Color Honey = Hex("#FFB347");
        public static readonly Color Coral = Hex("#E8566C");
        public static readonly Color Plum = Hex("#2B1638");
        public static readonly Color PlumLight = Hex("#4A2D52");
        public static readonly Color Dim = new Color(0.07f, 0.04f, 0.09f, 0.62f);
        public static readonly Color TextShadow = new Color(0.07f, 0.04f, 0.09f, 0.85f);

        // ---------- Text sizes ----------
        public const int TitleSize = 64;
        public const int HeadingSize = 34;
        public const int ButtonSize = 30;
        public const int BodySize = 28;
        public const int SmallSize = 24;
        public const int StatValueSize = 48;

        // ---------- Control sizes ----------
        public static readonly Vector2 ButtonSizeLarge = new Vector2(440f, 68f);
        public static readonly Vector2 ButtonSizeSmall = new Vector2(300f, 64f);
        public const float ButtonSpacing = 18f;

        private static Font displayFont;
        private static Font bodyFont;

        /// <summary>Fredoka SemiBold (SIL OFL 1.1): titles, headings and buttons.</summary>
        public static Font DisplayFont
        {
            get { return LoadFont(ref displayFont, DisplayFontPath); }
        }

        /// <summary>Nunito Bold (SIL OFL 1.1): body text, hints, stats and the HUD.</summary>
        public static Font BodyFont
        {
            get { return LoadFont(ref bodyFont, BodyFontPath); }
        }

        private static Font LoadFont(ref Font cached, string path)
        {
            if (cached == null)
            {
                cached = AssetDatabase.LoadAssetAtPath<Font>(path);
                if (cached == null)
                {
                    throw new System.InvalidOperationException("Font not found: " + path);
                }
            }
            return cached;
        }

        public static Color Hex(string hex)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(hex, out color))
            {
                throw new System.ArgumentException("Not a colour: " + hex);
            }
            return color;
        }
    }
}

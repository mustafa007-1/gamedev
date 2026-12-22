using UnityEngine;

namespace AnimatedFilmLookTools
{
    /// <summary>
    /// Every colour and number the animated-film look uses, in one place.
    /// Change values here and re-run the menu items to retune the whole game.
    /// </summary>
    internal static class AnimatedFilmPalette
    {
        public const string StylizedShaderName = "Stylized/Animated Film Lit";
        public const string StylizedShaderPath = "Assets/_Project/Content/Shaders/AnimatedFilm/AnimatedFilmLit.shader";
        public const string GeneratedFolder = "Assets/_Project/Content/Rendering/AnimatedFilmLook";
        public const string VolumeProfilePath = GeneratedFolder + "/AnimatedFilmVolumeProfile.asset";
        public const string SkyboxPath = GeneratedFolder + "/AnimatedFilmSky.mat";
        public const string LightsPrefabPath = "Assets/_Project/Content/Prefabs/Lighting/Lights.prefab";
        public const string VolumeObjectName = "Animated Film Volume";

        // Key light: warm, late-afternoon sun. The only light that casts shadows.
        public static readonly Color KeyLightColor = new Color(1.0f, 0.87f, 0.70f);
        public const float KeyLightIntensity = 1.15f;
        public static readonly Vector3 KeyLightAngles = new Vector3(42f, -38f, 0f);
        public const float KeyShadowStrength = 0.65f;

        // Fill light: cool sky blue from the opposite side, keeps shadow sides readable.
        public static readonly Color FillLightColor = new Color(0.60f, 0.70f, 1.0f);
        public const float FillLightIntensity = 0.3f;
        public static readonly Vector3 FillLightAngles = new Vector3(18f, 142f, 0f);

        // Bounce light: warm light coming up off the ground.
        public static readonly Color BounceLightColor = new Color(1.0f, 0.68f, 0.50f);
        public const float BounceLightIntensity = 0.15f;
        public static readonly Vector3 BounceLightAngles = new Vector3(-70f, 20f, 0f);

        // Ambient "trilight": blue sky above, soft rose at the horizon, warm earth below.
        public static readonly Color AmbientSky = new Color(0.52f, 0.58f, 0.80f);
        public static readonly Color AmbientEquator = new Color(0.58f, 0.50f, 0.56f);
        public static readonly Color AmbientGround = new Color(0.36f, 0.28f, 0.24f);

        // Atmospheric perspective: distant things fade into a soft lavender haze.
        public static readonly Color FogColor = new Color(0.62f, 0.64f, 0.82f);
        public const float FogStart = 45f;
        public const float FogEnd = 300f;

        // Sky
        public static readonly Color SkyTint = new Color(0.55f, 0.65f, 0.95f);
        public static readonly Color SkyGround = new Color(0.42f, 0.35f, 0.36f);
        public const float SkyExposure = 1.25f;
        public const float SkyAtmosphereThickness = 0.8f;
        public const float SkySunSize = 0.045f;

        // Post-processing grade
        public const float BloomThreshold = 0.95f;
        public const float BloomIntensity = 0.55f;
        public const float BloomScatter = 0.72f;
        public static readonly Color BloomTint = new Color(1.0f, 0.90f, 0.80f);
        public const float PostExposure = 0.15f;
        public const float Contrast = 6f;
        public const float Saturation = 18f;
        public const float WhiteBalanceTemperature = 6f;
        public static readonly Color SplitToneShadows = new Color(0.45f, 0.47f, 0.62f);
        public static readonly Color SplitToneHighlights = new Color(0.62f, 0.55f, 0.45f);
        public const float SplitToneBalance = -10f;
        public static readonly Color VignetteColor = new Color(0.12f, 0.08f, 0.18f);
        public const float VignetteIntensity = 0.22f;
        public const float VignetteSmoothness = 0.45f;
    }
}

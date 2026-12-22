using UnityEngine;

namespace UISubsurfaceTools
{
    /// <summary>One material preset for the "Hivewreck/UI Subsurface" shader.</summary>
    internal sealed class UISubsurfacePreset
    {
        public readonly string Name;
        public readonly string BaseHex;
        public readonly string ScatterHex;
        public readonly string RimHex;
        public readonly string InkHex;
        public readonly float BevelPx;
        public readonly float ThicknessPx;
        public readonly float CoreAlpha;
        public readonly float EdgeAlpha;
        public readonly float Wrap;
        public readonly float Transmission;
        public readonly float RimStrength;
        public readonly float CornerRadius;
        public readonly float HaloMargin;

        public UISubsurfacePreset(string name, string baseHex, string scatterHex, string rimHex, string inkHex,
            float bevelPx, float thicknessPx, float coreAlpha, float edgeAlpha, float wrap,
            float transmission, float rimStrength, float cornerRadius, float haloMargin)
        {
            Name = name;
            BaseHex = baseHex;
            ScatterHex = scatterHex;
            RimHex = rimHex;
            InkHex = inkHex;
            BevelPx = bevelPx;
            ThicknessPx = thicknessPx;
            CoreAlpha = coreAlpha;
            EdgeAlpha = edgeAlpha;
            Wrap = wrap;
            Transmission = transmission;
            RimStrength = rimStrength;
            CornerRadius = cornerRadius;
            HaloMargin = haloMargin;
        }

        public string MaterialPath { get { return UISubsurfacePalette.GeneratedFolder + "/UI_" + Name.Replace(" ", "") + ".mat"; } }

        public Color Ink { get { return UISubsurfacePalette.Hex(InkHex); } }
    }

    /// <summary>
    /// Every colour and number the subsurface UI uses, in one place.
    /// Keep in step with Tools/UISubsurface/preview_ui_subsurface.py, which measures contrast.
    /// </summary>
    internal static class UISubsurfacePalette
    {
        public const string ShaderName = "Hivewreck/UI Subsurface";
        public const string GeneratedFolder = "Assets/_Project/Content/Rendering/UISubsurface";

        public const string ButtonPrefabPath = "Assets/_Project/Content/Prefabs/UI/UIButton.prefab";

        // Warm set: honey wax buttons on alabaster panels. Matches the Hivewreck logo.
        public static readonly UISubsurfacePreset HoneyWax = new UISubsurfacePreset(
            "Honey Wax", "#F9D6A0", "#FF8C42", "#FFE8B8", "#2B1638",
            bevelPx: 6f, thicknessPx: 11f, coreAlpha: 0.97f, edgeAlpha: 0.6f, wrap: 0.55f,
            transmission: 0.45f, rimStrength: 0.7f, cornerRadius: 9f, haloMargin: 7f);

        public static readonly UISubsurfacePreset Alabaster = new UISubsurfacePreset(
            "Alabaster", "#F1E9E2", "#F3A98C", "#FFF7EF", "#2B1638",
            bevelPx: 12f, thicknessPx: 30f, coreAlpha: 0.93f, edgeAlpha: 0.66f, wrap: 0.55f,
            transmission: 0.35f, rimStrength: 0.55f, cornerRadius: 22f, haloMargin: 0f);

        // Cool set: frosted ice buttons on packed snow panels.
        public static readonly UISubsurfacePreset FrostedIce = new UISubsurfacePreset(
            "Frosted Ice", "#DDF1F8", "#46C3EE", "#F4FCFF", "#0F2538",
            bevelPx: 6f, thicknessPx: 11f, coreAlpha: 0.97f, edgeAlpha: 0.6f, wrap: 0.45f,
            transmission: 0.55f, rimStrength: 0.7f, cornerRadius: 9f, haloMargin: 7f);

        public static readonly UISubsurfacePreset PackedSnow = new UISubsurfacePreset(
            "Packed Snow", "#EEF4F7", "#8FD3EC", "#FFFFFF", "#0F2538",
            bevelPx: 12f, thicknessPx: 30f, coreAlpha: 0.93f, edgeAlpha: 0.66f, wrap: 0.45f,
            transmission: 0.35f, rimStrength: 0.55f, cornerRadius: 22f, haloMargin: 0f);

        // Dark set: the panels behind the menus and the HUD plates. Deep plum wax lit from
        // inside with coral, with a honey rim. Text on it is cream (#FFF3D6).
        public static readonly UISubsurfacePreset HiveShadow = new UISubsurfacePreset(
            "Hive Shadow", "#2B1638", "#E8566C", "#FFB347", "#FFF3D6",
            bevelPx: 12f, thicknessPx: 30f, coreAlpha: 0.9f, edgeAlpha: 0.72f, wrap: 0.5f,
            transmission: 0.3f, rimStrength: 0.6f, cornerRadius: 22f, haloMargin: 0f);

        public static readonly UISubsurfacePreset[] AllPresets = { HoneyWax, Alabaster, FrostedIce, PackedSnow, HiveShadow };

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

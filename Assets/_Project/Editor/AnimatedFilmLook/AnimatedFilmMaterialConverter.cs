using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AnimatedFilmLookTools
{
    /// <summary>
    /// Switches opaque URP Lit / Simple Lit materials to the animated-film shader, and back again.
    /// The shader uses URP's property names, so textures and colours carry over both ways.
    /// The original shader name is stored on each material, so Revert restores exactly what was there.
    /// </summary>
    internal static class AnimatedFilmMaterialConverter
    {
        private const string OriginalShaderTag = "AnimatedFilmOriginalShader";
        private const string ProjectRoot = "Assets/_Project";
        private static readonly string[] ConvertibleShaders =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Simple Lit",
        };

        public struct Report
        {
            public int Converted;
            public int SkippedTransparent;
            public int SkippedReadOnly;
            public int AlreadyConverted;

            public override string ToString()
            {
                return string.Format(
                    "Materials converted: {0}\nAlready converted: {1}\nLeft alone (transparent): {2}\nLeft alone (inside a model file, read-only): {3}",
                    Converted, AlreadyConverted, SkippedTransparent, SkippedReadOnly);
            }
        }

        public static Report ConvertAll()
        {
            Shader stylized = Shader.Find(AnimatedFilmPalette.StylizedShaderName);
            if (stylized == null)
            {
                throw new System.InvalidOperationException(
                    "Shader '" + AnimatedFilmPalette.StylizedShaderName + "' was not found. Check the Console for shader compile errors.");
            }

            Report report = new Report();
            foreach (Material material in FindProjectMaterials())
            {
                if (material.shader == stylized)
                {
                    report.AlreadyConverted++;
                    continue;
                }
                if (!IsConvertible(material.shader))
                {
                    continue;
                }
                if (IsTransparent(material))
                {
                    report.SkippedTransparent++;
                    continue;
                }
                if (!IsEditableMaterialFile(material))
                {
                    report.SkippedReadOnly++;
                    continue;
                }

                Undo.RecordObject(material, "Convert to Animated Film Lit");
                ApplyStylized(material, stylized);
                EditorUtility.SetDirty(material);
                report.Converted++;
            }

            AssetDatabase.SaveAssets();
            return report;
        }

        public static int RevertAll()
        {
            Shader stylized = Shader.Find(AnimatedFilmPalette.StylizedShaderName);
            int reverted = 0;
            foreach (Material material in FindProjectMaterials())
            {
                // Materials inside model files follow AnimatedFilmModelMaterialPostprocessor, not this.
                if (stylized == null || material.shader != stylized || !IsEditableMaterialFile(material))
                {
                    continue;
                }

                string originalName = material.GetTag(OriginalShaderTag, false, ConvertibleShaders[0]);
                Shader original = Shader.Find(originalName);
                if (original == null)
                {
                    Debug.LogWarning("Animated Film Look: could not find shader '" + originalName + "' for " + material.name, material);
                    continue;
                }

                Undo.RecordObject(material, "Revert Animated Film Lit");
                material.shader = original;
                material.SetOverrideTag(OriginalShaderTag, string.Empty);
                EditorUtility.SetDirty(material);
                reverted++;
            }
            AssetDatabase.SaveAssets();
            return reverted;
        }

        /// <summary>True for an opaque URP Lit / Simple Lit material: the only kind the stylized shader replaces.</summary>
        public static bool CanConvert(Material material)
        {
            return material != null && IsConvertible(material.shader) && !IsTransparent(material);
        }

        /// <summary>Switches one material to the stylized shader, remembering the original for Revert.</summary>
        public static void ApplyStylized(Material material, Shader stylized)
        {
            bool emissionOn = material.IsKeywordEnabled("_EMISSION");
            material.SetOverrideTag(OriginalShaderTag, material.shader.name);
            material.shader = stylized;
            // Keep the inspector toggle in step with the keyword URP/Lit left on the material.
            material.SetFloat("_EmissionEnabled", emissionOn ? 1f : 0f);
        }

        // The game's own content only: Unity's URP sample assets are not part of the game.
        private static IEnumerable<Material> FindProjectMaterials()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { ProjectRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material != null)
                {
                    yield return material;
                }
            }
        }

        private static bool IsConvertible(Shader shader)
        {
            return shader != null && System.Array.IndexOf(ConvertibleShaders, shader.name) >= 0;
        }

        private static bool IsTransparent(Material material)
        {
            return material.HasProperty("_Surface") && material.GetFloat("_Surface") > 0.5f;
        }

        // Materials embedded in FBX files can't be edited; only stand-alone .mat files can.
        private static bool IsEditableMaterialFile(Material material)
        {
            string path = AssetDatabase.GetAssetPath(material);
            return path.EndsWith(".mat", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}

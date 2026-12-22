using UnityEditor;
using UnityEngine;

namespace AnimatedFilmLookTools
{
    /// <summary>
    /// Gives the materials inside the game's model files (the Screecher, the shotgun, walls, rocks...) the animated-film
    /// shader as the models import. Those materials can't be edited as files, so the material converter skips them,
    /// and extracting them would break every prefab that points at them; switching them during import keeps every
    /// reference intact. Same rule as the converter: opaque URP Lit / Simple Lit only.
    /// To go back, delete this file and reimport the models (or bump <see cref="Version"/> after changing the rule).
    /// </summary>
    internal sealed class AnimatedFilmModelMaterialPostprocessor : AssetPostprocessor
    {
        private const string ModelRoot = "Assets/_Project/Content/Art/";
        private const uint Version = 1;

        /// <summary>Reimports every model under the art folder so the rule above reaches them now.</summary>
        public static string ReimportModels()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { ModelRoot.TrimEnd('/') });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return "Models reimported with the animated-film shader: " + guids.Length;
        }

        public override uint GetVersion()
        {
            return Version;
        }

        private void OnPostprocessMaterial(Material material)
        {
            if (!assetPath.StartsWith(ModelRoot, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // Import the shader first, and reimport the model if the shader file changes.
            context.DependsOnArtifact(AnimatedFilmPalette.StylizedShaderPath);
            if (!AnimatedFilmMaterialConverter.CanConvert(material))
            {
                return;
            }

            Shader stylized = AssetDatabase.LoadAssetAtPath<Shader>(AnimatedFilmPalette.StylizedShaderPath);
            if (stylized == null)
            {
                Debug.LogWarning("Animated Film Look: shader not found at " + AnimatedFilmPalette.StylizedShaderPath +
                                 "; " + assetPath + " keeps its URP material.");
                return;
            }
            AnimatedFilmMaterialConverter.ApplyStylized(material, stylized);
        }
    }
}

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UISubsurfaceTools
{
    /// <summary>
    /// The subsurface UI materials and the button prefab look. The full UI is built by
    /// Tools > Hivewreck UI > Build Full UI (UIOverhaulBuilder), which calls into this class.
    /// </summary>
    internal static class UISubsurfaceSetup
    {
        private const string Root = "Tools/Hivewreck UI/";
        private const string DialogTitle = "Subsurface UI";

        [MenuItem(Root + "Reset Materials to Palette", priority = 20)]
        private static void ResetMaterials()
        {
            bool proceed = EditorUtility.DisplayDialog(DialogTitle,
                "Overwrite the colours and numbers in the materials in " + UISubsurfacePalette.GeneratedFolder +
                " with the values in UISubsurfacePalette.cs?\n\nHand-tuned material values are lost.",
                "Reset", "Cancel");
            if (!proceed)
            {
                return;
            }
            EnsureMaterials(true);
            AssetDatabase.SaveAssets();
            string message = "Materials reset to the palette in " + UISubsurfacePalette.GeneratedFolder;
            Debug.Log("[Subsurface UI]\n" + message);
            EditorUtility.DisplayDialog(DialogTitle, message, "OK");
        }

        // ---------- Materials ----------

        /// <summary>
        /// Creates any missing preset material. Existing materials keep their values unless
        /// overwrite is true, so hand-tuning in the Inspector survives a rebuild.
        /// </summary>
        internal static Dictionary<UISubsurfacePreset, Material> EnsureMaterials(bool overwrite)
        {
            Shader shader = Shader.Find(UISubsurfacePalette.ShaderName);
            if (shader == null)
            {
                throw new System.InvalidOperationException("Shader not found: " + UISubsurfacePalette.ShaderName +
                                                           ". Check that UISubsurface.shader imported without errors.");
            }
            EnsureFolder(UISubsurfacePalette.GeneratedFolder);

            Dictionary<UISubsurfacePreset, Material> result = new Dictionary<UISubsurfacePreset, Material>();
            foreach (UISubsurfacePreset preset in UISubsurfacePalette.AllPresets)
            {
                result[preset] = EnsureMaterial(preset, shader, overwrite);
            }
            return result;
        }

        private static Material EnsureMaterial(UISubsurfacePreset preset, Shader shader, bool overwrite)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(preset.MaterialPath);
            bool created = material == null;
            if (created)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, preset.MaterialPath);
            }
            material.shader = shader;
            if (created || overwrite)
            {
                WritePreset(material, preset);
            }
            return material;
        }

        private static void WritePreset(Material material, UISubsurfacePreset preset)
        {
            material.SetColor("_BaseColor", UISubsurfacePalette.Hex(preset.BaseHex));
            material.SetColor("_ScatterColor", UISubsurfacePalette.Hex(preset.ScatterHex));
            material.SetColor("_RimColor", UISubsurfacePalette.Hex(preset.RimHex));
            material.SetColor("_InkColor", preset.Ink);
            material.SetFloat("_CornerRadius", preset.CornerRadius);
            material.SetFloat("_HaloPx", preset.HaloMargin);
            material.SetFloat("_BevelPx", preset.BevelPx);
            material.SetFloat("_ThicknessPx", preset.ThicknessPx);
            material.SetFloat("_CoreAlpha", preset.CoreAlpha);
            material.SetFloat("_EdgeAlpha", preset.EdgeAlpha);
            material.SetFloat("_Wrap", preset.Wrap);
            material.SetFloat("_TransmissionStrength", preset.Transmission);
            material.SetFloat("_RimStrength", preset.RimStrength);
            EditorUtility.SetDirty(material);
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        // ---------- Button prefab ----------

        /// <summary>
        /// Gives UIButton.prefab the subsurface look: the shader draws the shape and every
        /// state, the label takes the preset's ink, and UIButtonFeedback plays the sounds.
        /// </summary>
        internal static string StyleButtonPrefab(UISubsurfacePreset preset, Material material)
        {
            string path = UISubsurfacePalette.ButtonPrefabPath;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Image image = root.GetComponent<Image>();
                Button button = root.GetComponent<Button>();
                if (image == null || button == null)
                {
                    throw new System.InvalidOperationException(path + " needs an Image and a Button on its root.");
                }

                StyleImage(image, material);
                button.transition = Selectable.Transition.None; // the shader shows every state

                Text label = root.GetComponentInChildren<Text>(true);
                UISubsurfaceElement element = AddMissing<UISubsurfaceElement>(root);
                element.label = label;
                element.selectable = button;
                if (label != null)
                {
                    label.color = preset.Ink;
                }
                AddMissing<UIButtonFeedback>(root);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                return "Button prefab styled: " + path;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        internal static void StyleImage(Image image, Material material)
        {
            image.sprite = null; // the shader draws the shape; a sprite would only mask it
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.material = material;
        }

        private static T AddMissing<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            if (component == null)
            {
                component = target.AddComponent<T>();
            }
            return component;
        }
    }
}

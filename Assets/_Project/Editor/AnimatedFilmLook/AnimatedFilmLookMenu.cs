using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnimatedFilmLookTools
{
    /// <summary>
    /// Menu: Tools > Animated Film Look.
    /// "Convert Whole Project" runs every step; each step can also be run on its own.
    /// </summary>
    internal static class AnimatedFilmLookMenu
    {
        private const string Root = "Tools/Animated Film Look/";
        private const string DialogTitle = "Animated Film Look";

        [MenuItem(Root + "Convert Whole Project", priority = 0)]
        private static void ConvertWholeProject()
        {
            bool proceed = EditorUtility.DisplayDialog(DialogTitle,
                "This changes materials, the Lights prefab, enemy and pickup prefabs, and saves every scene in Build Settings.\n\n" +
                "Commit or back up your work before continuing.",
                "Convert", "Cancel");
            if (!proceed || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            List<string> log = new List<string>();
            try
            {
                log.Add(AnimatedFilmMaterialConverter.ConvertAll().ToString());
                log.Add(AnimatedFilmModelMaterialPostprocessor.ReimportModels());
                log.Add(AnimatedFilmSceneStyler.RestyleLightsPrefab());
                log.Add(AnimatedFilmTerrainStyler.RestyleTerrainLayers());
                log.Add(AnimatedFilmPrefabSetup.Run());
                log.Add(StyleAllBuildScenes());
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                log.Add("Stopped with an error: " + exception.Message + "\nSee the Console for details.");
            }
            Report(log);
        }

        [MenuItem(Root + "Steps/1. Convert Materials", priority = 20)]
        private static void ConvertMaterials()
        {
            Report(new List<string>
            {
                AnimatedFilmMaterialConverter.ConvertAll().ToString(),
                AnimatedFilmModelMaterialPostprocessor.ReimportModels(),
            });
        }

        [MenuItem(Root + "Steps/2. Restyle Lights Prefab", priority = 21)]
        private static void RestyleLights()
        {
            Report(new List<string> { AnimatedFilmSceneStyler.RestyleLightsPrefab() });
        }

        [MenuItem(Root + "Steps/3. Add Squash & Stretch + Camera Post-Processing to Prefabs", priority = 22)]
        private static void SetupPrefabs()
        {
            Report(new List<string> { AnimatedFilmPrefabSetup.Run() });
        }

        [MenuItem(Root + "Steps/4. Style Open Scene (sky, fog, grade) - not saved", priority = 23)]
        private static void StyleOpenScene()
        {
            AnimatedFilmSceneStyler.StyleActiveScene();
            Report(new List<string> { "Open scene styled. Save it to keep the changes." });
        }

        [MenuItem(Root + "Steps/5. Repaint Terrain Layers", priority = 24)]
        private static void RepaintTerrain()
        {
            Report(new List<string> { AnimatedFilmTerrainStyler.RestyleTerrainLayers() });
        }

        /// <summary>
        /// Batch-mode entry: the scene ambiance only (light rig, painted terrain, sky, fog, grade),
        /// saved into every Build Settings scene. Materials and prefabs are left alone.
        /// Unity.exe -batchmode -projectPath . -executeMethod AnimatedFilmLookTools.AnimatedFilmLookMenu.ApplyAmbianceFromCommandLine
        /// </summary>
        public static void ApplyAmbianceFromCommandLine()
        {
            int exitCode = 0;
            try
            {
                var log = new List<string>
                {
                    AnimatedFilmSceneStyler.RestyleLightsPrefab(),
                    AnimatedFilmTerrainStyler.RestyleTerrainLayers(),
                    StyleAllBuildScenes(),
                };
                Debug.Log("[Animated Film Look]\n" + string.Join("\n", log));
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
            }
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode); // never close an editor someone is working in
            }
        }

        /// <summary>
        /// Batch-mode entry: the material and prefab steps (animated-film shader on opaque URP materials,
        /// the same shader on the materials inside model files, squash and stretch on enemies, post-processing on
        /// prefab cameras). Scenes are left alone.
        /// Unity.exe -batchmode -projectPath . -executeMethod AnimatedFilmLookTools.AnimatedFilmLookMenu.ConvertMaterialsFromCommandLine
        /// </summary>
        public static void ConvertMaterialsFromCommandLine()
        {
            int exitCode = 0;
            try
            {
                var log = new List<string>
                {
                    AnimatedFilmMaterialConverter.ConvertAll().ToString(),
                    AnimatedFilmModelMaterialPostprocessor.ReimportModels(),
                    AnimatedFilmPrefabSetup.Run(),
                };
                Debug.Log("[Animated Film Look]\n" + string.Join("\n", log));
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                exitCode = 1;
            }
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        [MenuItem(Root + "Revert Materials to URP", priority = 50)]
        private static void RevertMaterials()
        {
            int reverted = AnimatedFilmMaterialConverter.RevertAll();
            Report(new List<string>
            {
                "Materials switched back to their original URP shader: " + reverted,
                "Materials inside model files keep the stylized shader while AnimatedFilmModelMaterialPostprocessor.cs exists. " +
                "Delete that file and reimport the models to switch them back too.",
            });
        }

        private static string StyleAllBuildScenes()
        {
            int styled = 0;
            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (!buildScene.enabled)
                {
                    continue;
                }
                EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
                AnimatedFilmSceneStyler.StyleActiveScene();
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                styled++;
            }
            return "Scenes styled and saved: " + styled;
        }

        private static void Report(List<string> lines)
        {
            string message = string.Join("\n\n", lines);
            Debug.Log("[Animated Film Look]\n" + message);
            EditorUtility.DisplayDialog(DialogTitle, message, "OK");
        }
    }
}

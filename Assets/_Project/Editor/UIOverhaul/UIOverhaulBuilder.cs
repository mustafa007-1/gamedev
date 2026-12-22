using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UIOverhaulTools
{
    /// <summary>
    /// Menu: Tools > Hivewreck UI > Build Full UI.
    /// Rebuilds every page of the main menu and in-game UI prefabs, styles the button prefab,
    /// adds the music volume hook, removes the old scene-only pages from MainMenu.unity and
    /// drops overrides that pointed at the old UI. The first run copies every file it changes
    /// into _StyleBackup/UIOverhaul; "Restore UI From Backup" puts them back.
    /// </summary>
    internal static class UIOverhaulBuilder
    {
        private const string MenuRoot = "Tools/Hivewreck UI/";
        private const string DialogTitle = "Hivewreck UI";
        private const string CarryPrefix = "__UIOverhaulCarry__";
        private const string CarrySeparator = "__";

        private const AdditionalCanvasShaderChannels SubsurfaceChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.TexCoord2 |
            AdditionalCanvasShaderChannels.TexCoord3;

        [MenuItem(MenuRoot + "Build Full UI", priority = 0)]
        private static void BuildInteractive()
        {
            bool proceed = EditorUtility.DisplayDialog(DialogTitle,
                "Rebuild every menu, HUD and results page?\n\nThis rewrites the two UIManager prefabs, " +
                "UIButton.prefab, the music prefabs, MainMenu.unity and the level scenes. The first run " +
                "copies them to " + UIOverhaulStyle.BackupFolder + ".",
                "Build", "Cancel");
            if (!proceed || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            Run(() => Build(false));
        }

        [MenuItem(MenuRoot + "Rebuild Level Card Thumbnails", priority = 1)]
        private static void RebuildThumbnailsInteractive()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Run(() =>
                {
                    SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
                    string message = UIOverhaulAssets.RebuildThumbnails() +
                                     "\nRun Build Full UI to put the new pictures on the cards.";
                    RestoreScenes(previous);
                    return message;
                });
            }
        }

        [MenuItem(MenuRoot + "Restore UI From Backup", priority = 50)]
        private static void RestoreInteractive()
        {
            bool proceed = EditorUtility.DisplayDialog(DialogTitle,
                "Copy the files saved in " + UIOverhaulStyle.BackupFolder + " back over the current ones?\n\n" +
                string.Join("\n", TargetPaths().Select(Path.GetFileName).ToArray()) + "\n\n" +
                "Any edit made to these files since the first build, including level design in the " +
                "scenes, is lost.", "Restore", "Cancel");
            if (proceed && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Run(Restore);
            }
        }

        /// <summary>
        /// Batch entry: Unity -batchmode -quit -projectPath . -executeMethod
        /// UIOverhaulTools.UIOverhaulBuilder.BuildFromCommandLine. Add -forceThumbnails to re-render the cards.
        /// </summary>
        public static void BuildFromCommandLine()
        {
            bool force = Array.IndexOf(Environment.GetCommandLineArgs(), "-forceThumbnails") >= 0;
            try
            {
                Debug.Log("[Hivewreck UI]\n" + Build(force));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void Run(Func<string> action)
        {
            string message;
            try
            {
                message = action();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                message = "Stopped with an error: " + exception.Message + "\nSee the Console for details.";
            }
            Debug.Log("[Hivewreck UI]\n" + message);
            EditorUtility.DisplayDialog(DialogTitle, message, "OK");
        }

        public static string Build(bool forceThumbnails)
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            var log = new List<string>();
            foreach (string path in TargetPaths())
            {
                BackupOnce(path);
            }

            // Objects a level scene added to an old page (Level 2's boss health bar) would be lost
            // with that page, so they are lifted to the scene root first and put back afterwards.
            foreach (string scene in UIOverhaulStyle.LevelScenes)
            {
                log.Add(LiftSceneAdditions(scene));
            }

            UIOverhaulKit kit = UIOverhaulAssets.Prepare(log, forceThumbnails);
            var factory = new UIFactory(kit);
            log.Add(EditPrefab(UIOverhaulStyle.MainMenuPrefab, root => MainMenuBuilder.Build(factory, root)));
            log.Add(EditPrefab(UIOverhaulStyle.InGamePrefab, root => InGameBuilder.Build(factory, root)));
            foreach (string music in UIOverhaulStyle.MusicPrefabs)
            {
                log.Add(EditPrefab(music, AddMusicVolume));
            }
            log.Add(EditPrefab(UIOverhaulStyle.BossBarPrefab, StyleBossBar));
            log.Add(EditPrefab(UIOverhaulStyle.LevelManagementPrefab, DropMissingOverridesUnder));
            log.Add(CleanMainMenuScene());
            foreach (string scene in UIOverhaulStyle.LevelScenes)
            {
                log.Add(CleanLevelScene(scene));
            }

            AssetDatabase.SaveAssets();
            RestoreScenes(previous);
            log.Add("Done. Backups of the original files: " + UIOverhaulStyle.BackupFolder);
            return string.Join("\n", log);
        }

        // ---------- Shared by the page builders ----------

        internal static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        /// <summary>1920 x 1080 reference, match 0.5, and the UV channels the subsurface shader reads.</summary>
        internal static void ConfigureCanvas(GameObject root)
        {
            Canvas canvas = root.GetComponent<Canvas>();
            if (canvas == null)
            {
                throw new InvalidOperationException(root.name + " has no Canvas.");
            }
            canvas.additionalShaderChannels |= SubsurfaceChannels;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = root.AddComponent<CanvasScaler>();
            }
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = UIOverhaulStyle.ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = UIOverhaulStyle.MatchWidthOrHeight;
        }

        internal static void ShowOnly(List<UIPage> pages, int index)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                pages[i].gameObject.SetActive(i == index);
            }
        }

        // ---------- Prefabs ----------

        private static string EditPrefab(string path, Func<GameObject, string> edit)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string message = edit(root);
                bool saved;
                PrefabUtility.SaveAsPrefabAsset(root, path, out saved);
                if (!saved)
                {
                    throw new InvalidOperationException("Could not save " + path);
                }
                return message;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static string AddMusicVolume(GameObject root)
        {
            AudioSource source = root.GetComponentInChildren<AudioSource>(true);
            if (source == null)
            {
                return "No AudioSource in " + root.name + "; music volume not hooked up.";
            }
            if (source.GetComponent<MusicVolume>() == null)
            {
                source.gameObject.AddComponent<MusicVolume>();
            }
            return "Music volume setting hooked up: " + root.name;
        }

        private static string DropMissingOverridesUnder(GameObject root)
        {
            int dropped = 0;
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                if (node.gameObject != root && HostsInGameUI(node.gameObject))
                {
                    dropped += DropMissingOverrides(node.gameObject, root.name);
                }
            }
            return "Stale UI overrides removed from " + root.name + ": " + dropped;
        }

        /// <summary>
        /// Removes overrides whose target object no longer exists in the source prefab, which is
        /// what the rebuilt pages leave behind. Overrides on objects that still exist are kept.
        /// </summary>
        private static int DropMissingOverrides(GameObject instanceRoot, string where)
        {
            PropertyModification[] modifications = PrefabUtility.GetPropertyModifications(instanceRoot);
            if (modifications == null)
            {
                return 0;
            }
            var kept = new List<PropertyModification>();
            foreach (PropertyModification modification in modifications)
            {
                if (modification.target == null)
                {
                    Debug.Log("[Hivewreck UI] Dropped stale override in " + where + " (" + instanceRoot.name + "): " +
                              modification.propertyPath + " = " + modification.value);
                    continue;
                }
                kept.Add(modification);
            }
            int dropped = modifications.Length - kept.Count;
            if (dropped > 0)
            {
                PrefabUtility.SetPropertyModifications(instanceRoot, kept.ToArray());
            }
            return dropped;
        }

        // ---------- Scenes ----------

        /// <summary>
        /// Deletes the pages MainMenu.unity added on top of the prefab (the old About, Instructions
        /// and Level Select) and reverts the instance, so the prefab's new pages are what shows.
        /// </summary>
        private static string CleanMainMenuScene()
        {
            Scene scene = EditorSceneManager.OpenScene(UIOverhaulStyle.MainMenuScene, OpenSceneMode.Single);
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(UIOverhaulStyle.MainMenuPrefab);
            int instances = 0;
            int removed = 0;
            foreach (GameObject instance in InstancesOf(scene, source))
            {
                foreach (AddedGameObject added in PrefabUtility.GetAddedGameObjects(instance))
                {
                    if (added.instanceGameObject != null)
                    {
                        UnityEngine.Object.DestroyImmediate(added.instanceGameObject);
                        removed++;
                    }
                }
                PrefabUtility.RevertPrefabInstance(instance, InteractionMode.AutomatedAction);
                instances++;
            }
            if (instances == 0)
            {
                throw new InvalidOperationException("No UIManagerMainMenu instance in " + UIOverhaulStyle.MainMenuScene);
            }
            VerifyPages(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "MainMenu.unity: old scene pages removed: " + removed + ", menu instance reverted to the prefab.";
        }

        private static string CleanLevelScene(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            string restored = RestoreSceneAdditions(scene);
            int dropped = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
                {
                    if (HostsInGameUI(node.gameObject))
                    {
                        dropped += DropMissingOverrides(node.gameObject, Path.GetFileName(path));
                    }
                }
            }
            VerifyPages(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return Path.GetFileName(path) + ": " + restored + "; stale UI overrides removed: " + dropped;
        }

        /// <summary>
        /// Moves every object the scene added under a page of the in-game UI to the scene root,
        /// named so RestoreSceneAdditions can put it back under the page of the same name.
        /// </summary>
        private static string LiftSceneAdditions(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var lifted = new List<string>();
            foreach (GameObject host in UIHosts(scene))
            {
                foreach (AddedGameObject added in PrefabUtility.GetAddedGameObjects(host))
                {
                    GameObject go = added.instanceGameObject;
                    UIPage page = go != null && go.transform.parent != null
                        ? go.transform.parent.GetComponentInParent<UIPage>()
                        : null;
                    if (page == null)
                    {
                        WarnIfAdditionWillBeLost(go, path);
                        continue;
                    }
                    go.transform.SetParent(null, false);
                    go.name = CarryPrefix + page.name + CarrySeparator + go.name;
                    lifted.Add(go.name);
                }
            }
            if (lifted.Count == 0)
            {
                return Path.GetFileName(path) + ": no scene-added UI to carry over";
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return Path.GetFileName(path) + ": lifted for carry-over: " + string.Join(", ", lifted);
        }

        /// <summary>
        /// The rebuild keeps the UI root but replaces everything under it. An object the scene
        /// added deeper than the root, outside any page, cannot be carried over, so say so.
        /// </summary>
        private static void WarnIfAdditionWillBeLost(GameObject added, string scenePath)
        {
            if (added == null || added.transform.parent == null)
            {
                return;
            }
            Transform parent = added.transform.parent;
            if (parent.GetComponentInParent<UIManager>() == null || parent.GetComponent<UIManager>() != null)
            {
                return; // not inside the UI, or directly on the UI root, which the rebuild keeps
            }
            Debug.LogWarning("[Hivewreck UI] " + Path.GetFileName(scenePath) + ": scene-added '" + added.name +
                             "' sits under '" + parent.name + "', which is not a page. The rebuild removes it.");
        }

        /// <summary>Fails the build if the rebuilt UI in this scene lost a page reference.</summary>
        private static void VerifyPages(Scene scene)
        {
            int managers = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (UIManager manager in root.GetComponentsInChildren<UIManager>(true))
                {
                    managers++;
                    if (manager.pages == null || manager.pages.Count == 0 || manager.pages.Contains(null))
                    {
                        throw new InvalidOperationException("UIManager '" + manager.name + "' in " + scene.path +
                                                            " has a missing page after the rebuild.");
                    }
                }
            }
            if (managers == 0)
            {
                throw new InvalidOperationException("No UIManager in " + scene.path + " after the rebuild.");
            }
        }

        /// <summary>Puts lifted objects back under the rebuilt page with the same name, on top.</summary>
        private static string RestoreSceneAdditions(Scene scene)
        {
            UIManager manager = null;
            foreach (GameObject host in UIHosts(scene))
            {
                manager = host.GetComponentInChildren<UIManager>(true);
                if (manager != null)
                {
                    break;
                }
            }
            int restored = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.name.StartsWith(CarryPrefix, StringComparison.Ordinal))
                {
                    continue;
                }
                string rest = root.name.Substring(CarryPrefix.Length);
                int split = rest.IndexOf(CarrySeparator, StringComparison.Ordinal);
                string pageName = split >= 0 ? rest.Substring(0, split) : "";
                string originalName = split >= 0 ? rest.Substring(split + CarrySeparator.Length) : rest;
                int index = manager != null ? manager.PageIndex(pageName) : -1;
                if (index < 0)
                {
                    throw new InvalidOperationException("No page named " + pageName + " to put " + originalName +
                                                        " back on in " + scene.path);
                }
                root.transform.SetParent(manager.pages[index].transform, false);
                root.transform.SetAsLastSibling();
                root.name = originalName;
                restored++;
            }
            return "scene-added UI carried over: " + restored;
        }

        private static List<GameObject> UIHosts(Scene scene)
        {
            var hosts = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
                {
                    if (HostsInGameUI(node.gameObject))
                    {
                        hosts.Add(node.gameObject);
                    }
                }
            }
            return hosts;
        }

        /// <summary>Resizes the boss health bar for the 1920 x 1080 canvas and gives its name the display face.</summary>
        private static string StyleBossBar(GameObject root)
        {
            Transform bar = root.transform.Find("HealthBar");
            Transform name = root.transform.Find("BossName");
            if (bar == null || name == null)
            {
                return "Boss health bar left as it was: expected children HealthBar and BossName.";
            }
            var barRect = (RectTransform)bar;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 1f);
            barRect.pivot = new Vector2(0.5f, 0.5f);
            barRect.anchoredPosition = new Vector2(0f, -100f);
            barRect.localScale = new Vector3(1.8f, 1.8f, 1f);

            var nameRect = (RectTransform)name;
            nameRect.anchorMin = nameRect.anchorMax = new Vector2(0.5f, 1f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.anchoredPosition = new Vector2(0f, -24f);
            nameRect.sizeDelta = new Vector2(900f, 44f);
            nameRect.localScale = Vector3.one;
            Text label = name.GetComponent<Text>();
            if (label != null)
            {
                UIFactory.ApplyText(label, label.text, UIOverhaulStyle.DisplayFont, 28, UIOverhaulStyle.Cream,
                    TextAnchor.MiddleCenter);
                UIFactory.FitDisplayText(label, 20);
                // Outline derives from Shadow, so look for each exact type.
                if (FindEffect(label, typeof(Shadow)) == null)
                {
                    UIFactory.AddShadow(label);
                }
                // The name sits over open sky, where a drop shadow alone is too faint. The original
                // prefab already has a thin black outline, so that one is restyled rather than doubled.
                var outline = (Outline)FindEffect(label, typeof(Outline)) ?? label.gameObject.AddComponent<Outline>();
                Color plum = UIOverhaulStyle.Plum;
                outline.effectColor = new Color(plum.r, plum.g, plum.b, 0.9f);
                outline.effectDistance = new Vector2(2f, -2f);
            }
            return "Boss health bar restyled: " + UIOverhaulStyle.BossBarPrefab;
        }

        private static Shadow FindEffect(Graphic graphic, Type effect)
        {
            foreach (Shadow existing in graphic.GetComponents<Shadow>())
            {
                if (existing.GetType() == effect)
                {
                    return existing;
                }
            }
            return null;
        }

        /// <summary>
        /// True for an outermost instance of UIManagerInGame or of LevelManagementAssests (which
        /// nests it). Only these can hold overrides on the rebuilt pages; other objects are left alone.
        /// </summary>
        private static bool HostsInGameUI(GameObject go)
        {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go))
            {
                return false;
            }
            string sourcePath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            return sourcePath == UIOverhaulStyle.InGamePrefab || sourcePath == UIOverhaulStyle.LevelManagementPrefab;
        }

        private static List<GameObject> InstancesOf(Scene scene, GameObject source)
        {
            var found = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = node.gameObject;
                    if (PrefabUtility.IsOutermostPrefabInstanceRoot(go) &&
                        PrefabUtility.GetCorrespondingObjectFromSource(go) == source)
                    {
                        found.Add(go);
                    }
                }
            }
            return found;
        }

        /// <summary>Reopens the scenes that were open before, if they all exist on disk.</summary>
        internal static void RestoreScenes(SceneSetup[] previous)
        {
            if (previous == null || previous.Length == 0)
            {
                return;
            }
            foreach (SceneSetup setup in previous)
            {
                if (string.IsNullOrEmpty(setup.path) || !File.Exists(UIOverhaulAssets.FullPath(setup.path)))
                {
                    return;
                }
            }
            EditorSceneManager.RestoreSceneManagerSetup(previous);
        }

        // ---------- Backup and restore ----------

        private static IEnumerable<string> TargetPaths()
        {
            yield return UIOverhaulStyle.MainMenuPrefab;
            yield return UIOverhaulStyle.InGamePrefab;
            yield return UISubsurfaceTools.UISubsurfacePalette.ButtonPrefabPath;
            yield return UIOverhaulStyle.LevelManagementPrefab;
            yield return UIOverhaulStyle.BossBarPrefab;
            foreach (string path in UIOverhaulStyle.MusicPrefabs)
            {
                yield return path;
            }
            yield return UIOverhaulStyle.MainMenuScene;
            foreach (string path in UIOverhaulStyle.LevelScenes)
            {
                yield return path;
            }
        }

        private static string BackupPathFor(string assetPath)
        {
            return UIOverhaulAssets.FullPath(Path.Combine(UIOverhaulStyle.BackupFolder, assetPath));
        }

        /// <summary>Copies the file once; later builds keep the original copy.</summary>
        private static void BackupOnce(string assetPath)
        {
            string target = BackupPathFor(assetPath);
            if (File.Exists(target))
            {
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(UIOverhaulAssets.FullPath(assetPath), target);
        }

        private static string Restore()
        {
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); // release open scenes

            int restored = 0;
            var missing = new List<string>();
            foreach (string path in TargetPaths())
            {
                string backup = BackupPathFor(path);
                if (!File.Exists(backup))
                {
                    missing.Add(path);
                    continue;
                }
                File.Copy(backup, UIOverhaulAssets.FullPath(path), true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                File.Delete(backup); // single use: the next build backs up the then-current file
                restored++;
            }
            RestoreScenes(previous);
            string message = "Files restored from backup: " + restored;
            if (missing.Count > 0)
            {
                message += "\nNo backup found for:\n  " + string.Join("\n  ", missing);
            }
            return message + "\nGenerated sprites and materials were left in place.";
        }
    }
}

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AnimatedFilmLookTools
{
    /// <summary>
    /// Adds squash and stretch to everything that can really be hurt (enemies and spawners, not the player), and turns on
    /// post-processing for cameras stored inside prefabs (the player camera lives in Player.prefab).
    /// </summary>
    internal static class AnimatedFilmPrefabSetup
    {
        private const string PrefabFolder = "Assets/_Project/Content/Prefabs";

        public static string Run()
        {
            int squashAdded = 0;
            int camerasEnabled = 0;

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool changed = false;
                    if (AddSquashStretch(root))
                    {
                        squashAdded++;
                        changed = true;
                    }
                    int cameras = EnablePrefabCameraPostProcessing(root);
                    if (cameras > 0)
                    {
                        camerasEnabled += cameras;
                        changed = true;
                    }
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return string.Format("Squash & stretch added to {0} prefabs.\nPost-processing switched on for {1} prefab cameras.",
                squashAdded, camerasEnabled);
        }

        private static bool AddSquashStretch(GameObject root)
        {
            // Walls and rocks carry an always-invincible Health just to soak up bullets; leave those alone.
            Health health = root.GetComponent<Health>();
            if (health == null || health.isAlwaysInvincible || root.CompareTag("Player") || root.GetComponent<SquashStretch>() != null)
            {
                return false;
            }
            SquashStretch squash = root.AddComponent<SquashStretch>();
            squash.SetDeformTarget(FindVisualRoot(root));
            return true;
        }

        /// <summary>
        /// The transform to squash: the model under the root, so the root's colliders and rigidbody keep their size.
        /// </summary>
        private static Transform FindVisualRoot(GameObject root)
        {
            Animator animator = root.GetComponentInChildren<Animator>(true);
            if (animator != null && animator.transform != root.transform)
            {
                return animator.transform;
            }

            Renderer renderer = root.GetComponentInChildren<Renderer>(true);
            if (renderer == null || renderer.transform == root.transform)
            {
                return root.transform;
            }

            // Climb to the child of the root that holds the renderer.
            Transform current = renderer.transform;
            while (current.parent != root.transform)
            {
                current = current.parent;
            }
            return current;
        }

        private static int EnablePrefabCameraPostProcessing(GameObject root)
        {
            int enabled = 0;
            foreach (UniversalAdditionalCameraData cameraData in root.GetComponentsInChildren<UniversalAdditionalCameraData>(true))
            {
                if (cameraData.renderPostProcessing || cameraData.renderType != CameraRenderType.Base)
                {
                    continue;
                }
                AnimatedFilmSceneStyler.EnablePostProcessing(cameraData);
                enabled++;
            }
            return enabled;
        }
    }
}

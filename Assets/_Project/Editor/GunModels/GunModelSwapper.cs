using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GunModelTools
{
    /// <summary>
    /// Gives the player's three guns models from the Kenney Blaster Kit (CC0, kenney.nl) and keeps everything that makes
    /// them play: the Gun component, fire point, animator and stats are untouched. Only the old meshes' renderers are
    /// removed (see OldModelParts), and the new model is fitted into the same space with its front on the old barrel
    /// end, so shots still leave the muzzle. Each gun also gets a HUD icon rendered from its new model. Safe to run
    /// again: a re-run keeps the model where the first run fitted it.
    /// </summary>
    internal static class GunModelSwapper
    {
        private const string KitFolder = "Assets/_Project/Content/Art/ThirdParty/KenneyBlasterKit/Models";
        private const string KitTexture = KitFolder + "/Textures/colormap.png";
        private const string IconFolder = "Assets/_Project/Content/Art/UI/WeaponIcons";
        private const string ModelChildName = "Blaster Model";
        private const int IconWidth = 512;
        private const int IconHeight = 256;
        private const float KitBarrelYaw = 180f; // Kenney's blasters point their barrels down local -Z
        private const float ViewModelScale = 0.65f; // the blocky blasters read bigger on screen than the thin old guns

        private readonly struct GunSwap
        {
            public readonly string Prefab;
            public readonly string Model;
            public readonly float Yaw;   // extra turn for a model that faces another way than the rest of the kit
            public readonly string Icon;

            public GunSwap(string prefab, string model, float yaw, string icon)
            {
                Prefab = prefab;
                Model = model;
                Yaw = yaw;
                Icon = icon;
            }
        }

        private static readonly GunSwap[] Swaps =
        {
            new GunSwap("Assets/_Project/Content/Prefabs/Guns/Pistols/Main/PlayerPistol.prefab", "blaster-c", 0f, "Pistol"),
            new GunSwap("Assets/_Project/Content/Prefabs/Guns/Shotguns/Main/Shotgun_C.prefab", "blaster-q", 0f, "Shotgun"),
            new GunSwap("Assets/_Project/Content/Prefabs/Guns/ElectroGun/Electro Gun.prefab", "blaster-d", 0f, "ElectroGun"),
        };

        [MenuItem("Tools/Gun Models/Swap In Kenney Blasters")]
        private static void SwapFromMenu()
        {
            string report = Run();
            Debug.Log("[Gun Models]\n" + report);
            EditorUtility.DisplayDialog("Gun Models", report, "OK");
        }

        /// <summary>Unity.exe -batchmode -projectPath . -executeMethod GunModelTools.GunModelSwapper.SwapFromCommandLine</summary>
        public static void SwapFromCommandLine()
        {
            int exitCode = 0;
            try
            {
                Debug.Log("[Gun Models]\n" + Run());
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

        public static string Run()
        {
            ConfigureKitTexture();
            Directory.CreateDirectory(IconFolder);
            var log = new List<string>();
            foreach (GunSwap swap in Swaps)
            {
                log.Add(SwapOne(swap));
            }
            AssetDatabase.SaveAssets();
            return string.Join("\n", log);
        }

        private static string SwapOne(GunSwap swap)
        {
            string modelPath = KitFolder + "/" + swap.Model + ".fbx";
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                throw new FileNotFoundException("Gun model not found: " + modelPath);
            }
            Sprite icon = RenderIcon(modelAsset, swap);

            GameObject root = PrefabUtility.LoadPrefabContents(swap.Prefab);
            try
            {
                Gun gun = root.GetComponentInChildren<Gun>(true);
                if (gun == null)
                {
                    throw new System.InvalidOperationException(swap.Prefab + " has no Gun component.");
                }

                Transform frame = gun.transform;
                List<Renderer> oldMeshes = FindGunMeshes(gun);
                Transform previous = FindDeep(root.transform, ModelChildName);
                Transform parent;
                GameObject model;
                if (previous != null)
                {
                    // A re-run: the old meshes may be gone already, so the new model takes the place the first run fitted.
                    parent = previous.parent;
                    model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, parent);
                    model.transform.SetLocalPositionAndRotation(previous.localPosition, previous.localRotation);
                    model.transform.localScale = previous.localScale;
                    model.transform.SetSiblingIndex(previous.GetSiblingIndex());
                    SetLayer(model.transform, previous.gameObject.layer);
                    Object.DestroyImmediate(previous.gameObject);
                }
                else
                {
                    if (oldMeshes.Count == 0)
                    {
                        throw new System.InvalidOperationException(swap.Prefab + " has no gun mesh to replace.");
                    }
                    parent = CommonAncestor(oldMeshes, frame);
                    model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, parent);
                    SetLayer(model.transform, oldMeshes[0].gameObject.layer);
                    FitModel(model.transform, frame, BoundsIn(frame, oldMeshes), gun.fireLocationTransform, swap.Yaw);
                }
                model.name = ModelChildName;
                string report = string.Format("{0}: {1} under '{2}', removing {3} old renderers ({4}).",
                    Path.GetFileNameWithoutExtension(swap.Prefab), swap.Model, parent.name, oldMeshes.Count,
                    string.Join(", ", oldMeshes.ConvertAll(r => r.name)));
                ModelSwapTools.OldModelParts.RemoveRenderers(oldMeshes);

                gun.weaponImage = icon;
                PrefabUtility.SaveAsPrefabAsset(root, swap.Prefab);
                return report;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // The gun's own meshes: not effects under the fire point, not a model this tool added before.
        private static List<Renderer> FindGunMeshes(Gun gun)
        {
            var meshes = new List<Renderer>();
            foreach (Renderer renderer in gun.GetComponentsInChildren<Renderer>(true))
            {
                bool isMesh = renderer is MeshRenderer || renderer is SkinnedMeshRenderer;
                bool isEffect = gun.fireLocationTransform != null && renderer.transform.IsChildOf(gun.fireLocationTransform);
                if (isMesh && !isEffect && renderer.gameObject.activeInHierarchy && FindAncestor(renderer.transform, ModelChildName) == null)
                {
                    meshes.Add(renderer);
                }
            }
            return meshes;
        }

        /// <summary>
        /// Lines the model's barrel up with the old gun's longest axis, scales it to fit inside the old gun's length and
        /// height (the kit's blasters are chunkier than the old models), centres it across that axis and puts its front
        /// where the old barrel ended.
        /// </summary>
        private static void FitModel(Transform model, Transform frame, Bounds oldBounds, Transform fireLocation, float yaw)
        {
            int axis = LongestAxis(oldBounds.size);
            float sign = 1f;
            if (fireLocation != null)
            {
                float toFire = frame.InverseTransformPoint(fireLocation.position)[axis] - oldBounds.center[axis];
                sign = toFire < 0f ? -1f : 1f;
            }
            Vector3 barrel = Vector3.zero;
            barrel[axis] = sign;
            Vector3 up = axis == 1 ? Vector3.forward : Vector3.up;

            model.rotation = frame.rotation * Quaternion.LookRotation(barrel, up) * Quaternion.Euler(0f, KitBarrelYaw + yaw, 0f);
            model.localScale = Vector3.one;
            Bounds fitted = BoundsIn(frame, new List<Renderer>(model.GetComponentsInChildren<Renderer>(true)));
            int upAxis = axis == 1 ? 2 : 1;
            float lengthRatio = oldBounds.size[axis] / Mathf.Max(fitted.size[axis], 0.0001f);
            float heightRatio = oldBounds.size[upAxis] / Mathf.Max(fitted.size[upAxis], 0.0001f);
            model.localScale = Vector3.one * (Mathf.Min(lengthRatio, heightRatio) * ViewModelScale);

            fitted = BoundsIn(frame, new List<Renderer>(model.GetComponentsInChildren<Renderer>(true)));
            Vector3 shift = oldBounds.center - fitted.center;
            shift[axis] = (oldBounds.center[axis] + oldBounds.extents[axis] * sign) - (fitted.center[axis] + fitted.extents[axis] * sign);
            model.position += frame.TransformVector(shift);
        }

        private static Sprite RenderIcon(GameObject modelAsset, GunSwap swap)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            var renderTexture = new RenderTexture(IconWidth, IconHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 8,
            };
            var objects = new List<GameObject>();
            Texture2D texture = null;
            try
            {
                var model = (GameObject)Object.Instantiate(modelAsset);
                objects.Add(model);
                SceneManager.MoveGameObjectToScene(model, scene);
                // Barrel to the right of the picture, turned a little towards the camera.
                model.transform.rotation = Quaternion.Euler(0f, 90f + KitBarrelYaw + swap.Yaw - 25f, 0f);

                Bounds bounds = WorldBounds(model);
                objects.Add(AddLight(scene, new Vector3(35f, -30f, 0f), 1.3f, new Color(1f, 0.95f, 0.88f)));
                objects.Add(AddLight(scene, new Vector3(-20f, 150f, 0f), 0.6f, new Color(0.75f, 0.82f, 1f)));

                var cameraObject = new GameObject("Icon Camera");
                objects.Add(cameraObject);
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.scene = scene;
                camera.orthographic = true;
                float aspect = (float)IconWidth / IconHeight;
                camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect) * 1.08f;
                camera.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
                camera.transform.position = bounds.center - camera.transform.forward * (bounds.extents.magnitude * 4f);
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = bounds.extents.magnitude * 10f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.targetTexture = renderTexture;
                camera.Render();
                camera.Render(); // the first frame can miss freshly compiled shader variants

                RenderTexture.active = renderTexture;
                texture = new Texture2D(IconWidth, IconHeight, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, IconWidth, IconHeight), 0, 0);
                texture.Apply();
                string path = IconFolder + "/" + swap.Icon + "Icon.png";
                File.WriteAllBytes(path, texture.EncodeToPNG());
                camera.targetTexture = null;
                return ImportSprite(path);
            }
            finally
            {
                RenderTexture.active = null;
                if (texture != null)
                {
                    Object.DestroyImmediate(texture);
                }
                foreach (GameObject created in objects)
                {
                    Object.DestroyImmediate(created);
                }
                renderTexture.Release();
                Object.DestroyImmediate(renderTexture);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static GameObject AddLight(Scene scene, Vector3 angles, float intensity, Color color)
        {
            var lightObject = new GameObject("Icon Light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            lightObject.transform.rotation = Quaternion.Euler(angles);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.None;
            return lightObject;
        }

        private static Sprite ImportSprite(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                throw new System.InvalidOperationException("Could not import icon " + path);
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Kenney's colour map is a palette of flat swatches: no mipmaps or filtering, or neighbouring colours bleed.
        private static void ConfigureKitTexture()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(KitTexture);
            if (importer == null)
            {
                throw new FileNotFoundException("Kenney colour map not found: " + KitTexture);
            }
            if (!importer.mipmapEnabled && importer.filterMode == FilterMode.Point)
            {
                return;
            }
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
        }

        private static Bounds BoundsIn(Transform frame, List<Renderer> renderers)
        {
            bool any = false;
            Bounds result = default;
            foreach (Renderer renderer in renderers)
            {
                if (!TryLocalBounds(renderer, out Bounds local))
                {
                    continue;
                }
                Vector3 min = local.min;
                Vector3 max = local.max;
                for (int corner = 0; corner < 8; corner++)
                {
                    var point = new Vector3((corner & 1) == 0 ? min.x : max.x, (corner & 2) == 0 ? min.y : max.y, (corner & 4) == 0 ? min.z : max.z);
                    Vector3 inFrame = frame.InverseTransformPoint(renderer.transform.TransformPoint(point));
                    if (!any)
                    {
                        result = new Bounds(inFrame, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        result.Encapsulate(inFrame);
                    }
                }
            }
            return result;
        }

        private static bool TryLocalBounds(Renderer renderer, out Bounds bounds)
        {
            bounds = default;
            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skinned)
            {
                mesh = skinned.sharedMesh;
            }
            else if (renderer.TryGetComponent(out MeshFilter filter))
            {
                mesh = filter.sharedMesh;
            }
            if (mesh == null)
            {
                return false;
            }
            bounds = mesh.bounds;
            return true;
        }

        private static Bounds WorldBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(root.transform.position, Vector3.one);
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }
            return bounds;
        }

        private static int LongestAxis(Vector3 size)
        {
            if (size.x >= size.y && size.x >= size.z)
            {
                return 0;
            }
            return size.y >= size.z ? 1 : 2;
        }

        private static Transform CommonAncestor(List<Renderer> renderers, Transform limit)
        {
            Transform ancestor = renderers[0].transform.parent != null ? renderers[0].transform.parent : limit;
            foreach (Renderer renderer in renderers)
            {
                while (ancestor != limit && !renderer.transform.IsChildOf(ancestor))
                {
                    ancestor = ancestor.parent;
                }
            }
            return ancestor.IsChildOf(limit) ? ancestor : limit;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child;
                }
            }
            return null;
        }

        private static Transform FindAncestor(Transform start, string name)
        {
            for (Transform current = start; current != null; current = current.parent)
            {
                if (current.name == name)
                {
                    return current;
                }
            }
            return null;
        }

        private static void SetLayer(Transform root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = layer;
            }
        }
    }
}

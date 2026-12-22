using System;
using System.Collections.Generic;
using System.IO;
using UISubsurfaceTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UIOverhaulTools
{
    /// <summary>The assets the page builders draw with.</summary>
    internal sealed class UIOverhaulKit
    {
        public Material HoneyWax;
        public Material HiveShadow;
        public GameObject ButtonPrefab;
        public Sprite Ring;
        public Sprite Pip;
        public Sprite Vignette;
        public Sprite Scrim;
        public Sprite SoftRect;
        public Sprite Check;
        public Sprite Lock;
        public Sprite Logo;
        public Sprite Crosshair;
        /// <summary>One per level scene; null where no thumbnail could be rendered.</summary>
        public Sprite[] LevelThumbnails;
    }

    /// <summary>
    /// Creates the materials, the small generated sprites (ring, hexagon pip, vignette, scrim,
    /// rounded rectangle, check mark) and the level-card thumbnails, then loads them.
    /// </summary>
    internal static class UIOverhaulAssets
    {
        private const int ThumbnailWidth = 640;
        private const int ThumbnailHeight = 360;
        private const float BlackThreshold = 0.02f;

        public static UIOverhaulKit Prepare(List<string> log, bool forceThumbnails)
        {
            UISubsurfaceSetup.EnsureFolder(UIOverhaulStyle.GeneratedArtFolder);
            UISubsurfaceSetup.EnsureFolder(UIOverhaulStyle.LevelCardFolder);

            Dictionary<UISubsurfacePreset, Material> materials = UISubsurfaceSetup.EnsureMaterials(false);
            var kit = new UIOverhaulKit
            {
                HoneyWax = materials[UISubsurfacePalette.HoneyWax],
                HiveShadow = materials[UISubsurfacePalette.HiveShadow],
            };
            log.Add(UISubsurfaceSetup.StyleButtonPrefab(UISubsurfacePalette.HoneyWax, kit.HoneyWax));
            kit.ButtonPrefab = Require<GameObject>(UISubsurfacePalette.ButtonPrefabPath);

            kit.Ring = WriteSprite("ring", 256, 256, RingAlpha, Vector4.zero);
            kit.Pip = WriteSprite("pip_hex", 64, 64, HexagonAlpha, Vector4.zero);
            kit.Vignette = WriteSprite("vignette", 512, 512, VignetteAlpha, Vector4.zero);
            kit.Scrim = WriteSprite("scrim_left", 512, 8, ScrimAlpha, Vector4.zero);
            kit.SoftRect = WriteSprite("soft_rect", 64, 64, SoftRectAlpha, new Vector4(20, 20, 20, 20));
            kit.Check = WriteSprite("check", 64, 64, CheckAlpha, Vector4.zero);
            kit.Lock = WriteSprite("lock", 128, 128, LockAlpha, Vector4.zero);
            kit.Logo = Require<Sprite>(UIOverhaulStyle.LogoPath);
            kit.Crosshair = Require<Sprite>(UIOverhaulStyle.CrosshairPath);
            log.Add("Generated sprites in " + UIOverhaulStyle.GeneratedArtFolder);

            kit.LevelThumbnails = PrepareThumbnails(log, forceThumbnails);
            return kit;
        }

        private static T Require<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("Missing asset: " + path);
            }
            return asset;
        }

        // ---------- Generated sprites ----------

        private delegate float AlphaFunction(float x, float y, int width, int height);

        private static Sprite WriteSprite(string name, int width, int height, AlphaFunction alpha, Vector4 border)
        {
            string assetPath = UIOverhaulStyle.GeneratedArtFolder + "/" + name + ".png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float a = Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f, width, height));
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);

            string fullPath = FullPath(assetPath);
            if (!File.Exists(fullPath) || !SameBytes(File.ReadAllBytes(fullPath), png))
            {
                File.WriteAllBytes(fullPath, png);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
            ConfigureSprite(assetPath, border, false);
            return Require<Sprite>(assetPath);
        }

        private static void ConfigureSprite(string assetPath, Vector4 border, bool compressed)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (importer == null)
            {
                throw new InvalidOperationException("No texture importer for " + assetPath);
            }
            bool changed = importer.textureType != TextureImporterType.Sprite ||
                           importer.spriteImportMode != SpriteImportMode.Single ||
                           importer.spriteBorder != border ||
                           importer.mipmapEnabled ||
                           !importer.alphaIsTransparency ||
                           importer.wrapMode != TextureWrapMode.Clamp;
            if (!changed)
            {
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.sRGBTexture = true;
            importer.textureCompression = compressed
                ? TextureImporterCompression.Compressed
                : TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Coverage of an edge at signed distance d (pixels, negative inside).</summary>
        private static float Coverage(float d)
        {
            return Mathf.Clamp01(0.5f - d);
        }

        private static float RingAlpha(float x, float y, int w, int h)
        {
            float cx = w * 0.5f, cy = h * 0.5f;
            float r = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            const float outer = 124f, inner = 98f;
            return Mathf.Min(Coverage(r - outer), Coverage(inner - r));
        }

        private static float HexagonAlpha(float x, float y, int w, int h)
        {
            // Pointy-top hexagon, signed distance in pixels.
            float px = Mathf.Abs(x - w * 0.5f);
            float py = Mathf.Abs(y - h * 0.5f);
            const float radius = 27f; // centre to edge
            const float k = 0.8660254f; // cos(30)
            float d = Mathf.Max(px * k + py * 0.5f, py) - radius;
            return Coverage(d);
        }

        private static float VignetteAlpha(float x, float y, int w, int h)
        {
            float u = (x / w) * 2f - 1f;
            float v = (y / h) * 2f - 1f;
            float r = Mathf.Sqrt(u * u + v * v) / 1.41421356f;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, r));
            return Mathf.Pow(t, 1.4f);
        }

        private static float ScrimAlpha(float x, float y, int w, int h)
        {
            float u = x / w;
            return 0.94f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, u)));
        }

        private static float SoftRectAlpha(float x, float y, int w, int h)
        {
            const float radius = 16f;
            float qx = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - radius);
            float qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
            return Coverage(d);
        }

        private static float CheckAlpha(float x, float y, int w, int h)
        {
            var p = new Vector2(x, y);
            float d = Mathf.Min(SegmentDistance(p, new Vector2(13f, 33f), new Vector2(26f, 19f)),
                                SegmentDistance(p, new Vector2(26f, 19f), new Vector2(51f, 46f)));
            return Coverage(d - 5f);
        }

        /// <summary>A padlock: rounded body, a shackle on top and a keyhole cut out.</summary>
        private static float LockAlpha(float x, float y, int w, int h)
        {
            var p = new Vector2(x, y);

            const float bodyRadius = 12f;
            float qx = Mathf.Abs(x - 64f) - (40f - bodyRadius);
            float qy = Mathf.Abs(y - 42f) - (30f - bodyRadius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            float body = Coverage(outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - bodyRadius);

            float arc = y >= 72f ? Mathf.Abs((p - new Vector2(64f, 72f)).magnitude - 24f) : float.MaxValue;
            float legs = Mathf.Min(SegmentDistance(p, new Vector2(40f, 72f), new Vector2(40f, 60f)),
                                   SegmentDistance(p, new Vector2(88f, 72f), new Vector2(88f, 60f)));
            float shackle = Coverage(Mathf.Min(arc, legs) - 7f);

            float keyhole = Mathf.Max(Coverage((p - new Vector2(64f, 48f)).magnitude - 8f),
                                      Coverage(SegmentDistance(p, new Vector2(64f, 48f), new Vector2(64f, 28f)) - 4f));
            return Mathf.Max(body * (1f - keyhole), shackle);
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        // ---------- Level thumbnails ----------

        /// <summary>Menu entry point: re-renders every level card thumbnail.</summary>
        public static string RebuildThumbnails()
        {
            var log = new List<string>();
            UISubsurfaceSetup.EnsureFolder(UIOverhaulStyle.LevelCardFolder);
            PrepareThumbnails(log, true);
            return string.Join("\n", log);
        }

        private static Sprite[] PrepareThumbnails(List<string> log, bool force)
        {
            string[] scenes = UIOverhaulStyle.LevelScenes;
            var sprites = new Sprite[scenes.Length];
            for (int i = 0; i < scenes.Length; i++)
            {
                string assetPath = UIOverhaulStyle.LevelCardFolder + "/" + Path.GetFileNameWithoutExtension(scenes[i]) + ".png";
                if (force || !File.Exists(FullPath(assetPath)))
                {
                    log.Add(RenderThumbnail(scenes[i], assetPath));
                }
                if (File.Exists(FullPath(assetPath)))
                {
                    ConfigureSprite(assetPath, Vector4.zero, true);
                    sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                }
            }
            return sprites;
        }

        private static string RenderThumbnail(string scenePath, string assetPath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Camera camera = FindSceneCamera(scene);
            if (camera == null)
            {
                return "No camera in " + scenePath + "; its level card has no picture.";
            }

            var target = new RenderTexture(ThumbnailWidth, ThumbnailHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            Texture2D image = null;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                camera.Render(); // the first frame can still miss materials that finish loading during it
                RenderTexture.active = target;
                image = new Texture2D(ThumbnailWidth, ThumbnailHeight, TextureFormat.RGB24, false, false);
                image.ReadPixels(new Rect(0, 0, ThumbnailWidth, ThumbnailHeight), 0, 0);
                image.Apply();
                if (MeanBrightness(image) < BlackThreshold)
                {
                    return "The camera in " + scenePath + " rendered black; its level card has no picture.";
                }
                File.WriteAllBytes(FullPath(assetPath), image.EncodeToPNG());
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                return "Level card thumbnail: " + assetPath;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                if (image != null)
                {
                    UnityEngine.Object.DestroyImmediate(image);
                }
            }
        }

        /// <summary>The enabled MainCamera-tagged camera, else the first enabled camera.</summary>
        internal static Camera FindSceneCamera(Scene scene)
        {
            Camera fallback = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Camera camera in root.GetComponentsInChildren<Camera>(false))
                {
                    if (!camera.enabled || camera.targetTexture != null)
                    {
                        continue;
                    }
                    if (camera.CompareTag("MainCamera"))
                    {
                        return camera;
                    }
                    if (fallback == null)
                    {
                        fallback = camera;
                    }
                }
            }
            return fallback;
        }

        private static float MeanBrightness(Texture2D image)
        {
            Color32[] pixels = image.GetPixels32();
            double sum = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                sum += pixels[i].r + pixels[i].g + pixels[i].b;
            }
            return (float)(sum / (pixels.Length * 3.0 * 255.0));
        }

        internal static string FullPath(string assetPath)
        {
            return Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
        }
    }
}

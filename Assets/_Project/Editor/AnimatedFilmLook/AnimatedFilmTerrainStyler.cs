using System.IO;
using UnityEditor;
using UnityEngine;

namespace AnimatedFilmLookTools
{
    /// <summary>
    /// Repaints the terrain in the animated-film style. Each shared TerrainLayer gets a generated,
    /// tileable, hand-painted-looking texture (soft colour bands instead of photographic grain) and
    /// loses its normal map, so the ground reads as smooth painted shapes under the key/fill rig.
    /// The layers are changed in place, so every terrain keeps its painted splat layout.
    /// </summary>
    internal static class AnimatedFilmTerrainStyler
    {
        private const string LayerFolder = "Assets/_Project/Content/Art/Terrain Textures and Layers";
        private const string PaintedFolder = LayerFolder + "/Painted";
        private const int TextureSize = 512;

        private enum Pattern { Sand, Dirt, Cliff }

        private struct Recipe
        {
            public string Layer;
            public Pattern Pattern;
            public Color Shadow;
            public Color Base;
            public Color Highlight;
            public Color Crevice;
            public float TileSize;
            public int Seed;
        }

        private static readonly Color CreviceColor = Rgb(0.42f, 0.30f, 0.40f);

        // Warm apricot sand, rose-clay dirt and terracotta cliffs with plum shadow lines: the same
        // warm-sun / lavender-haze palette as the light rig, fog and UI.
        private static readonly Recipe[] Recipes =
        {
            Sand("Sand_Layer", Rgb(0.83f, 0.52f, 0.42f), Rgb(0.93f, 0.66f, 0.45f), Rgb(0.98f, 0.80f, 0.58f), 11),
            Sand("Sand_2_Layer", Rgb(0.80f, 0.48f, 0.42f), Rgb(0.90f, 0.60f, 0.46f), Rgb(0.97f, 0.75f, 0.58f), 23),
            Dirt("Dirt_Layer", Rgb(0.55f, 0.30f, 0.30f), Rgb(0.72f, 0.42f, 0.33f), Rgb(0.84f, 0.55f, 0.40f), 31),
            Dirt("Dirt_2_Layer", Rgb(0.60f, 0.36f, 0.34f), Rgb(0.78f, 0.50f, 0.40f), Rgb(0.88f, 0.64f, 0.48f), 43),
            Dirt("Dirt_3_Layer", Rgb(0.50f, 0.32f, 0.36f), Rgb(0.66f, 0.42f, 0.40f), Rgb(0.80f, 0.56f, 0.48f), 57),
            Dirt("Dirt_Simple_Layer", Rgb(0.70f, 0.44f, 0.36f), Rgb(0.84f, 0.58f, 0.42f), Rgb(0.92f, 0.70f, 0.50f), 61),
            Cliff("Cliff_1_Layer", Rgb(0.62f, 0.36f, 0.34f), Rgb(0.70f, 0.40f, 0.32f), Rgb(0.80f, 0.50f, 0.36f), 71),
            Cliff("Cliff_2_Layer", Rgb(0.64f, 0.40f, 0.38f), Rgb(0.74f, 0.46f, 0.38f), Rgb(0.84f, 0.58f, 0.44f), 83),
        };

        /// <summary>Generates the painted textures and points every known terrain layer at them.</summary>
        public static string RestyleTerrainLayers()
        {
            EnsureFolder(PaintedFolder);
            int restyled = 0;
            string missing = "";
            foreach (Recipe recipe in Recipes)
            {
                string layerPath = LayerFolder + "/" + recipe.Layer + ".terrainlayer";
                TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
                if (layer == null)
                {
                    missing += " " + recipe.Layer;
                    continue;
                }
                layer.diffuseTexture = WriteTexture(recipe);
                layer.normalMapTexture = null;
                layer.maskMapTexture = null;
                layer.tileSize = new Vector2(recipe.TileSize, recipe.TileSize);
                layer.tileOffset = Vector2.zero;
                layer.metallic = 0f;
                layer.smoothness = 0f;
                layer.diffuseRemapMin = Vector4.zero;
                layer.diffuseRemapMax = Vector4.one;
                EditorUtility.SetDirty(layer);
                restyled++;
            }
            AssetDatabase.SaveAssets();
            string report = "Terrain layers repainted: " + restyled + " of " + Recipes.Length;
            return missing.Length == 0 ? report : report + " (not found:" + missing + ")";
        }

        // ---------- Texture generation ----------

        private static Texture2D WriteTexture(Recipe recipe)
        {
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGB24, false);
            var pixels = new Color[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    pixels[y * TextureSize + x] = Shade(recipe, (float)x / TextureSize, (float)y / TextureSize);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();

            string path = PaintedFolder + "/" + recipe.Layer.Replace("_Layer", "") + "_painted.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new System.InvalidOperationException("Unity did not import the painted texture " + path);
            }
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = TextureSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color Shade(Recipe recipe, float u, float v)
        {
            switch (recipe.Pattern)
            {
                case Pattern.Sand:
                    return SandColor(recipe, u, v);
                case Pattern.Cliff:
                    return CliffColor(recipe, u, v);
                default:
                    return DirtColor(recipe, u, v);
            }
        }

        // Broad soft dunes with thin, wind-blown ripple crests.
        private static Color SandColor(Recipe r, float u, float v)
        {
            float tone = Paint(Stretch(Fbm(u, v, 3, 3, 4, r.Seed), 2.0f), 4);
            float warp = Fbm(u, v, 2, 2, 3, r.Seed + 5) - 0.5f;
            float ripple = Mathf.Sin(2f * Mathf.PI * (v * 9f + warp * 2.2f)) * 0.5f + 0.5f;
            float crest = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 0.97f, ripple));
            return Color.Lerp(Ramp(r, tone), r.Highlight, crest * 0.35f);
        }

        // Soft clay blotches with a few long horizontal brush strokes.
        private static Color DirtColor(Recipe r, float u, float v)
        {
            float blotch = Fbm(u, v, 3, 3, 3, r.Seed);
            float stroke = Fbm(u, v, 2, 12, 2, r.Seed + 9) - 0.5f; // few cells across, many down: long horizontal strokes
            return Ramp(r, Paint(Stretch(blotch + stroke * 0.3f, 1.7f), 4));
        }

        // Rock strata: six wavy bands (a multiple of three, so the colour cycle tiles) with
        // plum crevice lines between them.
        private static Color CliffColor(Recipe r, float u, float v)
        {
            float band = v * 6f + (Fbm(u, v, 3, 3, 3, r.Seed) - 0.5f) * 1.6f;
            int index = ((Mathf.FloorToInt(band) % 3) + 3) % 3;
            float within = band - Mathf.Floor(band);
            Color strata = index == 0 ? r.Shadow : index == 1 ? r.Base : r.Highlight;

            float shade = Paint(Stretch(Fbm(u, v, 6, 3, 3, r.Seed + 3), 1.6f), 3);
            strata = Color.Lerp(strata * 0.88f, Color.Lerp(strata, r.Highlight, 0.25f), shade);
            strata.a = 1f;

            float edge = Mathf.Min(within, 1f - within);
            float crevice = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.06f, edge));
            return Color.Lerp(strata, r.Crevice, crevice * 0.8f);
        }

        /// <summary>Soft posterisation: flat bands of tone with smooth, painted edges between them.</summary>
        private static float Paint(float t, int steps)
        {
            float scaled = Mathf.Clamp01(t) * steps;
            float band = Mathf.Floor(scaled);
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, scaled - band));
            return Mathf.Clamp01((band + blend) / steps);
        }

        private static float Stretch(float value, float contrast)
        {
            return Mathf.Clamp01((value - 0.5f) * contrast + 0.5f);
        }

        private static Color Ramp(Recipe r, float t)
        {
            return t < 0.5f ? Color.Lerp(r.Shadow, r.Base, t * 2f) : Color.Lerp(r.Base, r.Highlight, (t - 0.5f) * 2f);
        }

        // ---------- Tileable noise ----------

        /// <summary>Fractal value noise on the unit square that wraps at its edges.</summary>
        private static float Fbm(float u, float v, int periodX, int periodY, int octaves, int seed)
        {
            float sum = 0f;
            float amplitude = 0.5f;
            float total = 0f;
            for (int octave = 0; octave < octaves; octave++)
            {
                sum += amplitude * ValueNoise(u * periodX, v * periodY, periodX, periodY, seed + octave * 101);
                total += amplitude;
                amplitude *= 0.5f;
                periodX *= 2;
                periodY *= 2;
            }
            return sum / total;
        }

        private static float ValueNoise(float x, float y, int periodX, int periodY, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = Wrap(x0, periodX), xb = Wrap(x0 + 1, periodX);
            int ya = Wrap(y0, periodY), yb = Wrap(y0 + 1, periodY);
            float bottom = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx);
            float top = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        private static int Wrap(int value, int period)
        {
            return ((value % period) + period) % period;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        // ---------- Helpers ----------

        private static Recipe Sand(string layer, Color shadow, Color baseColor, Color highlight, int seed)
        {
            return Make(layer, Pattern.Sand, shadow, baseColor, highlight, 18f, seed);
        }

        private static Recipe Dirt(string layer, Color shadow, Color baseColor, Color highlight, int seed)
        {
            return Make(layer, Pattern.Dirt, shadow, baseColor, highlight, 14f, seed);
        }

        private static Recipe Cliff(string layer, Color shadow, Color baseColor, Color highlight, int seed)
        {
            return Make(layer, Pattern.Cliff, shadow, baseColor, highlight, 16f, seed);
        }

        private static Recipe Make(string layer, Pattern pattern, Color shadow, Color baseColor, Color highlight,
            float tileSize, int seed)
        {
            return new Recipe
            {
                Layer = layer, Pattern = pattern, Shadow = shadow, Base = baseColor, Highlight = highlight,
                Crevice = CreviceColor, TileSize = tileSize, Seed = seed,
            };
        }

        private static Color Rgb(float r, float g, float b)
        {
            return new Color(r, g, b, 1f);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}

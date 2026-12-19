using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using P = AnimatedFilmLookTools.AnimatedFilmPalette;

namespace AnimatedFilmLookTools
{
    /// <summary>
    /// Lighting, sky, fog and colour grading for the animated-film look.
    /// </summary>
    internal static class AnimatedFilmSceneStyler
    {
        /// <summary>
        /// Rebuilds the shared Lights prefab (used by every level through LevelManagementAssests) as a
        /// key / fill / bounce rig. The original rig was six equal lights from every side, which flattens all shading.
        /// Extra lights are switched off, not deleted.
        /// </summary>
        public static string RestyleLightsPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(P.LightsPrefabPath) == null)
            {
                return "Lights prefab not found at " + P.LightsPrefabPath + "; lights left unchanged.";
            }

            GameObject root = PrefabUtility.LoadPrefabContents(P.LightsPrefabPath);
            try
            {
                Light[] lights = root.GetComponentsInChildren<Light>(true);
                int directionalIndex = 0;
                foreach (Light light in lights)
                {
                    if (light.type != LightType.Directional)
                    {
                        continue;
                    }
                    switch (directionalIndex)
                    {
                        case 0:
                            ConfigureLight(light, "Key Light (warm sun)", P.KeyLightColor, P.KeyLightIntensity, P.KeyLightAngles, LightShadows.Soft);
                            light.shadowStrength = P.KeyShadowStrength;
                            break;
                        case 1:
                            ConfigureLight(light, "Fill Light (cool sky)", P.FillLightColor, P.FillLightIntensity, P.FillLightAngles, LightShadows.None);
                            break;
                        case 2:
                            ConfigureLight(light, "Bounce Light (warm ground)", P.BounceLightColor, P.BounceLightIntensity, P.BounceLightAngles, LightShadows.None);
                            break;
                        default:
                            light.gameObject.SetActive(false);
                            break;
                    }
                    directionalIndex++;
                }
                PrefabUtility.SaveAsPrefabAsset(root, P.LightsPrefabPath);
                return string.Format("Lights prefab: {0} directional lights restyled as key/fill/bounce; {1} switched off.",
                    Mathf.Min(directionalIndex, 3), Mathf.Max(0, directionalIndex - 3));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Applies ambient light, fog, sky, the global post-processing volume and camera settings to the open scene.</summary>
        public static void StyleActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            VolumeProfile profile = GetOrCreateVolumeProfile();
            Material sky = GetOrCreateSkybox();

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = P.AmbientSky;
            RenderSettings.ambientEquatorColor = P.AmbientEquator;
            RenderSettings.ambientGroundColor = P.AmbientGround;
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = P.FogColor;
            RenderSettings.fogStartDistance = P.FogStart;
            RenderSettings.fogEndDistance = P.FogEnd;

            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();

            EnsureGlobalVolume(scene, profile);
            EnablePostProcessingOnCameras(scene);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        public static void EnablePostProcessing(UniversalAdditionalCameraData cameraData)
        {
            if (cameraData.renderType == CameraRenderType.Base)
            {
                cameraData.renderPostProcessing = true;
            }
        }

        private static void ConfigureLight(Light light, string name, Color color, float intensity, Vector3 angles, LightShadows shadows)
        {
            light.gameObject.name = name;
            light.gameObject.SetActive(true);
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
            light.transform.rotation = Quaternion.Euler(angles);
        }

        private static void EnsureGlobalVolume(Scene scene, VolumeProfile profile)
        {
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (rootObject.name != P.VolumeObjectName)
                {
                    continue;
                }
                Volume existing = rootObject.GetComponent<Volume>();
                if (existing != null)
                {
                    Undo.RecordObject(existing, "Animated Film Volume");
                    existing.sharedProfile = profile;
                    return;
                }
            }

            GameObject volumeObject = new GameObject(P.VolumeObjectName);
            Undo.RegisterCreatedObjectUndo(volumeObject, "Create Animated Film Volume");
            SceneManager.MoveGameObjectToScene(volumeObject, scene);
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        private static void EnablePostProcessingOnCameras(Scene scene)
        {
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                foreach (Camera camera in rootObject.GetComponentsInChildren<Camera>(true))
                {
                    UniversalAdditionalCameraData cameraData = camera.GetComponent<UniversalAdditionalCameraData>();
                    if (cameraData == null)
                    {
                        cameraData = Undo.AddComponent<UniversalAdditionalCameraData>(camera.gameObject);
                    }
                    Undo.RecordObject(cameraData, "Enable post-processing");
                    EnablePostProcessing(cameraData);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(cameraData);
                }
            }
        }

        // Reuses the profile if it exists, so tweaks made to it in the Inspector survive re-running the tool.
        private static VolumeProfile GetOrCreateVolumeProfile()
        {
            VolumeProfile existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(P.VolumeProfilePath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(P.GeneratedFolder);
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, P.VolumeProfilePath);

            Tonemapping tonemapping = AddOverride<Tonemapping>(profile);
            tonemapping.mode.value = TonemappingMode.Neutral;

            Bloom bloom = AddOverride<Bloom>(profile);
            bloom.threshold.value = P.BloomThreshold;
            bloom.intensity.value = P.BloomIntensity;
            bloom.scatter.value = P.BloomScatter;
            bloom.tint.value = P.BloomTint;

            ColorAdjustments colorAdjustments = AddOverride<ColorAdjustments>(profile);
            colorAdjustments.postExposure.value = P.PostExposure;
            colorAdjustments.contrast.value = P.Contrast;
            colorAdjustments.saturation.value = P.Saturation;

            WhiteBalance whiteBalance = AddOverride<WhiteBalance>(profile);
            whiteBalance.temperature.value = P.WhiteBalanceTemperature;

            SplitToning splitToning = AddOverride<SplitToning>(profile);
            splitToning.shadows.value = P.SplitToneShadows;
            splitToning.highlights.value = P.SplitToneHighlights;
            splitToning.balance.value = P.SplitToneBalance;

            Vignette vignette = AddOverride<Vignette>(profile);
            vignette.color.value = P.VignetteColor;
            vignette.intensity.value = P.VignetteIntensity;
            vignette.smoothness.value = P.VignetteSmoothness;

            foreach (VolumeComponent component in profile.components)
            {
                EditorUtility.SetDirty(component);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // Volume components must be stored inside the profile asset or they are lost on reload.
        private static T AddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static Material GetOrCreateSkybox()
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(P.SkyboxPath);
            if (existing != null)
            {
                return existing;
            }

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null)
            {
                return RenderSettings.skybox;
            }

            EnsureFolder(P.GeneratedFolder);
            Material sky = new Material(skyShader);
            sky.SetColor("_SkyTint", P.SkyTint);
            sky.SetColor("_GroundColor", P.SkyGround);
            sky.SetFloat("_Exposure", P.SkyExposure);
            sky.SetFloat("_AtmosphereThickness", P.SkyAtmosphereThickness);
            sky.SetFloat("_SunSize", P.SkySunSize);
            AssetDatabase.CreateAsset(sky, P.SkyboxPath);
            return sky;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
    }
}

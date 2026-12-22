using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CreatureModelTools
{
    /// <summary>
    /// Gives the five insect enemies animated creatures from Quaternius' Easy Animated Enemy Pack (CC0): spiders on the
    /// ground, wasps in the air, the Hive Queen as a big wasp. Everything that makes them play is kept: the Enemy and
    /// attacker scripts, colliders, NavMesh agents, health and ragdoll. Only the old meshes' renderers are removed
    /// (see OldModelParts); their objects stay. Each creature also gets a hit area fitted to its own mesh
    /// (see CreatureHitAreaBuilder), so shots land where it is drawn.
    /// Each creature gets an animator controller driven by the Enemy's own idle / move / attack booleans, and a death
    /// animation started by RagdollHandler. Safe to run again: it replaces what it added before.
    /// </summary>
    internal static class CreatureModelSwapper
    {
        private const string KitFolder = "Assets/_Project/Content/Art/ThirdParty/QuaterniusEasyEnemies";
        private const string ControllerFolder = "Assets/_Project/Content/Animation/Creatures";
        private const string MaterialFolder = "Assets/_Project/Content/Materials/Creatures";
        private const string PreviewFolder = "Logs/CreaturePreviews";
        private const string WrapperName = "Creature Model";
        private const string DeadBool = "Dead";
        private const int PreviewWidth = 640;
        private const int PreviewHeight = 400;

        private sealed class CreatureSwap
        {
            public string Name;
            public string Prefab;
            public string Model;
            public string IdleClip;
            public string MoveClip;
            public string AttackClip;
            public string DeathClip;
            public bool Grounded;      // feet on the old model's lowest point; otherwise centred
            public float Size = 1f;    // largest dimension, relative to the old model's
            public float Yaw;          // turns the model if it faces another way than +Z
            public Color Tint = Color.white;
            public float TintStrength;
        }

        private static readonly CreatureSwap[] Swaps =
        {
            new CreatureSwap
            {
                Name = "GroundMelee", Prefab = "Assets/_Project/Content/Prefabs/Enemies/GroundMelee.prefab", Model = "Spider",
                IdleClip = "_Idle", MoveClip = "_Walk", AttackClip = "_Attack", DeathClip = "_Death", Grounded = true,
            },
            new CreatureSwap
            {
                Name = "GroundShooter", Prefab = "Assets/_Project/Content/Prefabs/Enemies/GroundShooterEnemy.prefab", Model = "Spider",
                IdleClip = "_Idle", MoveClip = "_Walk", AttackClip = "_Attack", DeathClip = "_Death", Grounded = true,
                Tint = new Color(0.30f, 0.75f, 0.70f), TintStrength = 0.75f,
            },
            new CreatureSwap
            {
                Name = "FlyingShooter", Prefab = "Assets/_Project/Content/Prefabs/Enemies/FlyingShooterEnemy.prefab", Model = "Wasp",
                IdleClip = "_Flying", MoveClip = "_Flying", AttackClip = "_Attack", DeathClip = "_Death",
            },
            new CreatureSwap
            {
                Name = "FlyingSelfDestruct", Prefab = "Assets/_Project/Content/Prefabs/Enemies/FlyingSelfDestructingEnemy.prefab", Model = "Wasp",
                IdleClip = "_Flying", MoveClip = "_Flying", AttackClip = "_Attack", DeathClip = "_Death",
                Tint = new Color(1.00f, 0.42f, 0.25f), TintStrength = 0.8f,
            },
            new CreatureSwap
            {
                Name = "HiveQueen", Prefab = "Assets/_Project/Content/Prefabs/Enemies/Boss.prefab", Model = "Wasp",
                IdleClip = "_Flying", MoveClip = "_Flying", AttackClip = "_Attack", DeathClip = "_Death",
                Tint = new Color(0.62f, 0.38f, 0.95f), TintStrength = 0.7f,
            },
        };

        [MenuItem("Tools/Creature Models/Swap In Quaternius Creatures")]
        private static void SwapFromMenu()
        {
            string report = Run();
            Debug.Log("[Creature Models]\n" + report);
            EditorUtility.DisplayDialog("Creature Models", report, "OK");
        }

        /// <summary>Unity.exe -batchmode -projectPath . -executeMethod CreatureModelTools.CreatureModelSwapper.SwapFromCommandLine</summary>
        public static void SwapFromCommandLine()
        {
            int exitCode = 0;
            try
            {
                Debug.Log("[Creature Models]\n" + Run());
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
            EnsureFolder(ControllerFolder);
            EnsureFolder(MaterialFolder);
            Directory.CreateDirectory(PreviewFolder);
            ConfigureModelImport(KitFolder + "/Spider.fbx");
            ConfigureModelImport(KitFolder + "/Wasp.fbx");

            var log = new List<string>
            {
                CreatureHitAreaBuilder.ConfigureLayers(),
                CreatureHitAreaBuilder.MovePlayerProjectiles(),
            };
            foreach (CreatureSwap swap in Swaps)
            {
                log.Add(SwapOne(swap));
            }
            // The previews are only for checking by eye; a failed render must not fail a swap that worked.
            foreach (CreatureSwap swap in Swaps)
            {
                try
                {
                    RenderPreview(swap);
                }
                catch (System.Exception exception)
                {
                    log.Add(swap.Name + ": preview not rendered (" + exception.Message + ").");
                }
            }
            return string.Join("\n", log);
        }

        private static string SwapOne(CreatureSwap swap)
        {
            string modelPath = KitFolder + "/" + swap.Model + ".fbx";
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                throw new FileNotFoundException("Creature model not found: " + modelPath);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(swap.Prefab);
            try
            {
                Enemy enemy = root.GetComponentInChildren<Enemy>(true);
                if (enemy == null)
                {
                    throw new System.InvalidOperationException(swap.Prefab + " has no Enemy component.");
                }
                Transform frame = enemy.transform;
                Vector3 anchor;
                float oldSize;
                int layer;
                string hidden;

                Transform previous = FindChild(frame, WrapperName);
                if (previous != null)
                {
                    // A re-run: the old meshes are already hidden, and the wrapper remembers where and how big they were.
                    anchor = previous.localPosition;
                    oldSize = previous.localScale.x;
                    layer = previous.gameObject.layer;
                    hidden = "already hidden";
                    Object.DestroyImmediate(previous.gameObject);
                }
                else
                {
                    List<Renderer> oldMeshes = FindVisibleMeshes(root);
                    if (oldMeshes.Count == 0)
                    {
                        throw new System.InvalidOperationException(swap.Prefab + " has no visible model to replace.");
                    }
                    Bounds oldBounds = BoundsIn(frame, oldMeshes);
                    anchor = swap.Grounded ? new Vector3(oldBounds.center.x, oldBounds.min.y, oldBounds.center.z) : oldBounds.center;
                    oldSize = Mathf.Max(oldBounds.size.x, oldBounds.size.y, oldBounds.size.z);
                    layer = oldMeshes[0].gameObject.layer;
                    hidden = string.Format("hid {0} meshes, old size {1}", oldMeshes.Count, oldBounds.size.ToString("F2"));
                    ModelSwapTools.OldModelParts.RemoveRenderers(oldMeshes);
                }

                // The wrapper sits on the old model's feet (or centre, for flyers) and is scaled to its largest
                // dimension, so the creature inside it is fitted to a unit box. Squash and stretch pivots there too.
                var wrapper = new GameObject(WrapperName);
                wrapper.layer = layer;
                wrapper.transform.SetParent(frame, false);
                wrapper.transform.localPosition = anchor;
                wrapper.transform.localScale = Vector3.one * oldSize;
                var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, wrapper.transform);
                SetLayer(model.transform, layer);
                FitModel(model.transform, wrapper.transform, swap);
                ApplyTint(model, swap);

                Animator animator = model.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = model.AddComponent<Animator>();
                }
                FillBoolNames(enemy);
                animator.runtimeAnimatorController = BuildController(swap, modelPath, enemy);
                animator.applyRootMotion = false;
                enemy.animator = animator;

                SquashStretch squash = root.GetComponentInChildren<SquashStretch>(true);
                if (squash != null)
                {
                    squash.SetDeformTarget(wrapper.transform);
                }

                string death = "no ragdoll: removed on death";
                RagdollHandler ragdoll = root.GetComponentInChildren<RagdollHandler>(true);
                if (ragdoll != null)
                {
                    ragdoll.deathAnimator = animator;
                    ragdoll.deathBoolName = DeadBool;
                    ragdoll.attachOnDeath = BodyPart(ragdoll);
                    death = "death animation" + (ragdoll.attachOnDeath != null ? ", falls with '" + ragdoll.attachOnDeath.name + "'" : "");
                }

                // Shots land on the creature's outline, not on the old model's hidden colliders.
                Health health = root.GetComponentInChildren<Health>(true);
                CreatureHitAreaBuilder.Build(model, health);
                int movedColliders = CreatureHitAreaBuilder.KeepOldBodyOutOfShots(root, wrapper.transform);

                PrefabUtility.SaveAsPrefabAsset(root, swap.Prefab);
                return string.Format("{0}: {1} ({2}); {3}; hit area from its skinned mesh, {4} old colliders moved out of shots.",
                    swap.Name, swap.Model, death, hidden, movedColliders);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Some enemies never had animations, so their boolean names are blank; the creature needs all three.
        private static void FillBoolNames(Enemy enemy)
        {
            if (string.IsNullOrEmpty(enemy.idleBooleanName)) { enemy.idleBooleanName = "idle"; }
            if (string.IsNullOrEmpty(enemy.moveBooleanName)) { enemy.moveBooleanName = "moving"; }
            if (string.IsNullOrEmpty(enemy.attackBooleanName)) { enemy.attackBooleanName = "attacking"; }
        }

        // The meshes a player can see: visible, active, not a creature this tool added. Hidden hitboxes and
        // placeholder shapes are left out, so they don't throw off the size.
        private static List<Renderer> FindVisibleMeshes(GameObject root)
        {
            var meshes = new List<Renderer>();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                bool isMesh = renderer is MeshRenderer || renderer is SkinnedMeshRenderer;
                if (isMesh && renderer.enabled && renderer.gameObject.activeInHierarchy && FindAncestor(renderer.transform, WrapperName) == null)
                {
                    meshes.Add(renderer);
                }
            }
            return meshes;
        }

        /// <summary>
        /// Fits the creature into its wrapper's unit box: faces it along the enemy's forward, scales its largest
        /// dimension to the box's, and stands it on the wrapper's origin (ground enemies) or centres it there (flyers).
        /// </summary>
        private static void FitModel(Transform model, Transform wrapper, CreatureSwap swap)
        {
            model.localRotation = Quaternion.Euler(0f, swap.Yaw, 0f);
            model.localScale = Vector3.one;
            model.localPosition = Vector3.zero;
            Bounds fitted = BoundsIn(wrapper, new List<Renderer>(model.GetComponentsInChildren<Renderer>(true)));
            float largest = Mathf.Max(fitted.size.x, fitted.size.y, fitted.size.z, 0.0001f);
            model.localScale = Vector3.one * (swap.Size / largest);

            fitted = BoundsIn(wrapper, new List<Renderer>(model.GetComponentsInChildren<Renderer>(true)));
            Vector3 shift = -fitted.center;
            if (swap.Grounded)
            {
                shift.y = -fitted.min.y;
            }
            model.localPosition += shift;
        }

        /// <summary>
        /// One controller per creature. The Enemy script sets its idle / move / attack booleans; RagdollHandler sets
        /// Dead. Any State transitions all require Dead to be false, so nothing leaves the death animation.
        /// A re-run rebuilds the same controller file, so its GUID and every reference to it stay. The controller is
        /// saved before the prefab that uses it, so a later failure can't leave a prefab on an unsaved controller.
        /// </summary>
        private static AnimatorController BuildController(CreatureSwap swap, string modelPath, Enemy enemy)
        {
            AnimationClip idleClip = FindClip(modelPath, swap.IdleClip);
            AnimationClip moveClip = FindClip(modelPath, swap.MoveClip);
            AnimationClip attackClip = FindClip(modelPath, swap.AttackClip);
            AnimationClip deathClip = FindClip(modelPath, swap.DeathClip);

            string path = ControllerFolder + "/" + swap.Name + ".controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            }
            else
            {
                ClearController(controller);
            }
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            controller.AddParameter(DeadBool, AnimatorControllerParameterType.Bool);

            AnimatorState idle = AddState(machine, "Idle", idleClip);
            AnimatorState move = AddState(machine, "Move", moveClip);
            AnimatorState attack = AddState(machine, "Attack", attackClip);
            AnimatorState death = AddState(machine, "Death", deathClip);
            machine.defaultState = idle;

            // First match wins: attacking beats moving beats idling.
            AddBoolTransition(controller, machine, attack, enemy.attackBooleanName);
            AddBoolTransition(controller, machine, move, enemy.moveBooleanName);
            AddBoolTransition(controller, machine, idle, enemy.idleBooleanName);
            AnimatorStateTransition toDeath = machine.AddAnyStateTransition(death);
            toDeath.AddCondition(AnimatorConditionMode.If, 0f, DeadBool);
            toDeath.canTransitionToSelf = false;
            toDeath.hasExitTime = false;
            toDeath.duration = 0.1f;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void ClearController(AnimatorController controller)
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
            {
                machine.RemoveAnyStateTransition(transition);
            }
            foreach (ChildAnimatorState child in machine.states)
            {
                machine.RemoveState(child.state);
            }
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                controller.RemoveParameter(parameter);
            }
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip)
        {
            AnimatorState state = machine.AddState(name);
            state.motion = clip;
            return state;
        }

        private static void AddBoolTransition(AnimatorController controller, AnimatorStateMachine machine, AnimatorState target, string boolName)
        {
            if (string.IsNullOrEmpty(boolName))
            {
                return;
            }
            bool exists = false;
            foreach (AnimatorControllerParameter parameter in controller.parameters)
            {
                exists |= parameter.name == boolName;
            }
            if (!exists)
            {
                controller.AddParameter(boolName, AnimatorControllerParameterType.Bool);
            }
            AnimatorStateTransition transition = machine.AddAnyStateTransition(target);
            transition.AddCondition(AnimatorConditionMode.If, 0f, boolName);
            transition.AddCondition(AnimatorConditionMode.IfNot, 0f, DeadBool);
            transition.canTransitionToSelf = false;
            transition.hasExitTime = false;
            transition.duration = 0.12f;
        }

        private static AnimationClip FindClip(string modelPath, string suffix)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__") && clip.name.EndsWith(suffix))
                {
                    return clip;
                }
            }
            throw new FileNotFoundException("No clip ending in '" + suffix + "' in " + modelPath);
        }

        // Generic rig; idle, walk, flying and attack loop, death and jump play once.
        private static void ConfigureModelImport(string modelPath)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer == null)
            {
                throw new FileNotFoundException("Creature model not found: " + modelPath);
            }
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                // Import with the Generic rig first, so the clip list below is the one for that rig.
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.SaveAndReimport();
            }
            bool changed = false;
            ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                bool loop = !clip.name.EndsWith("_Death") && !clip.name.EndsWith("_Jump");
                if (clip.loopTime != loop || importer.clipAnimations.Length == 0)
                {
                    clip.loopTime = loop;
                    changed = true;
                }
            }
            if (!changed)
            {
                return;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        // Recolours the creature's opaque materials into tinted copies; the light and dark pattern is kept.
        private static void ApplyTint(GameObject model, CreatureSwap swap)
        {
            if (swap.TintStrength <= 0f)
            {
                return;
            }
            string folder = MaterialFolder + "/" + swap.Name;
            EnsureFolder(folder);
            var copies = new Dictionary<Material, Material>();
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material source = materials[i];
                    if (source == null || (source.HasProperty("_Surface") && source.GetFloat("_Surface") > 0.5f))
                    {
                        continue;
                    }
                    if (!copies.TryGetValue(source, out Material copy))
                    {
                        copy = TintedCopy(source, folder + "/" + source.name + ".mat", swap);
                        copies.Add(source, copy);
                    }
                    materials[i] = copy;
                }
                renderer.sharedMaterials = materials;
            }
        }

        private static Material TintedCopy(Material source, string path, CreatureSwap swap)
        {
            var tinted = new Material(source) { name = source.name };
            if (tinted.HasProperty("_BaseColor"))
            {
                Color original = tinted.GetColor("_BaseColor");
                Color target = swap.Tint * (0.4f + original.grayscale);
                target.a = original.a;
                tinted.SetColor("_BaseColor", Color.Lerp(original, target, swap.TintStrength));
            }
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(tinted, path);
                return tinted;
            }
            EditorUtility.CopySerialized(tinted, existing); // keeps the file's GUID, so prefab links survive a re-run
            Object.DestroyImmediate(tinted);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        // The ragdoll part highest in the hierarchy is the body; the model rides on it once the ragdoll falls.
        private static Transform BodyPart(RagdollHandler ragdoll)
        {
            if (ragdoll.ragdollAnimator == null)
            {
                return null;
            }
            Transform best = null;
            int bestDepth = int.MaxValue;
            Transform top = ragdoll.ragdollAnimator.transform;
            foreach (Collider collider in top.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.enabled || collider.isTrigger || collider.transform == top)
                {
                    continue;
                }
                int depth = 0;
                for (Transform t = collider.transform; t != top && t != null; t = t.parent)
                {
                    depth++;
                }
                if (depth < bestDepth)
                {
                    bestDepth = depth;
                    best = collider.transform;
                }
            }
            return best;
        }

        // A posed look at each prefab from in front and a little to the side, for checking size and facing.
        private static void RenderPreview(CreatureSwap swap)
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            var renderTexture = new RenderTexture(PreviewWidth, PreviewHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                antiAliasing = 4,
            };
            var objects = new List<GameObject>();
            Texture2D texture = null;
            try
            {
                var prefab = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(swap.Prefab), scene);
                objects.Add(prefab);
                prefab.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Enemy enemy = prefab.GetComponentInChildren<Enemy>(true);
                Animator animator = enemy != null ? enemy.animator : null;
                if (animator != null)
                {
                    FindClip(KitFolder + "/" + swap.Model + ".fbx", swap.IdleClip).SampleAnimation(animator.gameObject, 0.3f);
                }

                Bounds bounds = WorldBounds(prefab);
                objects.Add(AddLight(scene, new Vector3(40f, 150f, 0f), 1.2f));
                objects.Add(AddLight(scene, new Vector3(20f, -30f, 0f), 0.5f));
                var cameraObject = new GameObject("Preview Camera");
                objects.Add(cameraObject);
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.scene = scene;
                camera.fieldOfView = 30f;
                Transform frame = enemy != null ? enemy.transform : prefab.transform;
                Vector3 view = Quaternion.AngleAxis(35f, Vector3.up) * frame.forward + Vector3.up * 0.35f;
                camera.transform.position = bounds.center + view.normalized * (bounds.extents.magnitude * 4f);
                camera.transform.LookAt(bounds.center);
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = bounds.extents.magnitude * 20f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.32f, 0.27f, 0.34f);
                camera.targetTexture = renderTexture;
                camera.Render();
                camera.Render();

                RenderTexture.active = renderTexture;
                texture = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, PreviewWidth, PreviewHeight), 0, 0);
                texture.Apply();
                File.WriteAllBytes(PreviewFolder + "/" + swap.Name + ".png", texture.EncodeToPNG());
                camera.targetTexture = null;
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

        private static GameObject AddLight(Scene scene, Vector3 angles, float intensity)
        {
            var lightObject = new GameObject("Preview Light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            lightObject.transform.rotation = Quaternion.Euler(angles);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return lightObject;
        }

        private static Bounds BoundsIn(Transform frame, List<Renderer> renderers)
        {
            bool any = false;
            Bounds result = default;
            foreach (Renderer renderer in renderers)
            {
                Mesh mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                    : renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (mesh == null)
                {
                    continue;
                }
                Vector3 min = mesh.bounds.min;
                Vector3 max = mesh.bounds.max;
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

        private static Bounds WorldBounds(GameObject root)
        {
            var bounds = new Bounds(root.transform.position, Vector3.zero);
            bool any = false;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer)
                {
                    continue;
                }
                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            return bounds;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static Transform FindChild(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).name == name)
                {
                    return parent.GetChild(i);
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

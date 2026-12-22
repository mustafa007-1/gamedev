using UnityEditor;
using UnityEngine;

namespace CreatureModelTools
{
    /// <summary>
    /// Gives each creature a hit area that is its outline: a collider made from its own skinned mesh, posed as it is
    /// drawn (see CreatureHitArea). Player shots go on their own layer, which meets the hit area but no longer the old
    /// model's hidden colliders; those keep the body's physics, door triggers and ragdoll. Called by
    /// CreatureModelSwapper.
    /// </summary>
    internal static class CreatureHitAreaBuilder
    {
        private const string PlayerProjectileFolder = "Assets/_Project/Content/Prefabs/Projectiles/Player";
        private const string SurfaceName = "Hit Area";
        private const int PlayerProjectileSlot = 12;
        private const int HitAreaSlot = 13;

        /// <summary>Names the shot and hit area layers and sets what they meet. Safe to run again.</summary>
        public static string ConfigureLayers()
        {
            int shot = EnsureLayer(PlayerProjectileSlot, CreatureHitArea.PlayerProjectileLayerName);
            int area = EnsureLayer(HitAreaSlot, CreatureHitArea.HitAreaLayerName);
            int enemy = RequireLayer("Enemy");
            int explosions = RequireLayer("Default");
            for (int other = 0; other < 32; other++)
            {
                Physics.IgnoreLayerCollision(area, other, other != shot && other != explosions);
            }
            Physics.IgnoreLayerCollision(shot, enemy, true);
            SaveSettings("ProjectSettings/DynamicsManager.asset");
            return string.Format("Layers: player shots on {0}, hit areas on {1}; shots pass Enemy, hit areas meet only shots and Default.", shot, area);
        }

        /// <summary>Puts the player's projectiles on the shot layer (they were on Ignore Raycast, like door triggers).</summary>
        public static string MovePlayerProjectiles()
        {
            int shot = RequireLayer(CreatureHitArea.PlayerProjectileLayerName);
            int ignoreRaycast = RequireLayer("Ignore Raycast");
            int moved = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PlayerProjectileFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool changed = false;
                    foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (part.gameObject.layer == ignoreRaycast)
                        {
                            part.gameObject.layer = shot;
                            changed = true;
                        }
                    }
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        moved++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return "Player projectiles moved to the shot layer: " + moved + ".";
        }

        /// <summary>
        /// Moves the old model's solid colliders to the Enemy layer, which player shots pass. They stay on, so the body
        /// still blocks, trips door triggers and falls as a ragdoll. Returns how many were moved.
        /// </summary>
        public static int KeepOldBodyOutOfShots(GameObject root, Transform wrapper)
        {
            int enemy = RequireLayer("Enemy");
            int moved = 0;
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.isTrigger && !collider.transform.IsChildOf(wrapper) && collider.gameObject.layer != enemy)
                {
                    collider.gameObject.layer = enemy;
                    moved++;
                }
            }
            return moved;
        }

        /// <summary>
        /// Adds the hit area to a creature model: a mesh collider in the skin's own space (it takes the posed mesh at
        /// run time, and the rest pose until then), a kinematic body for it on the model root, and the Health it
        /// damages.
        /// </summary>
        public static void Build(GameObject model, Health owner)
        {
            SkinnedMeshRenderer skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin == null || skin.sharedMesh == null)
            {
                throw new System.InvalidOperationException(model.name + " has no skinned mesh to make a hit area from.");
            }
            var surfaceObject = new GameObject(SurfaceName) { layer = RequireLayer(CreatureHitArea.HitAreaLayerName) };
            surfaceObject.transform.SetParent(skin.transform, false);
            var surface = surfaceObject.AddComponent<MeshCollider>();
            surface.convex = false;
            surface.cookingOptions = CreatureHitArea.Cooking; // cooked often: no cleaning or welding
            surface.sharedMesh = skin.sharedMesh;

            CreatureHitArea hitArea = model.GetComponent<CreatureHitArea>();
            if (hitArea == null)
            {
                hitArea = model.AddComponent<CreatureHitArea>(); // brings its Rigidbody
            }
            hitArea.owner = owner;
            hitArea.skin = skin;
            hitArea.surface = surface;
            Rigidbody body = model.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        }

        private static int EnsureLayer(int slot, string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0)
            {
                return existing;
            }
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layer = tagManager.FindProperty("layers").GetArrayElementAtIndex(slot);
            if (!string.IsNullOrEmpty(layer.stringValue))
            {
                throw new System.InvalidOperationException("Layer " + slot + " is already '" + layer.stringValue + "'; can't name it " + name + ".");
            }
            layer.stringValue = name;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            SaveSettings("ProjectSettings/TagManager.asset");
            return slot;
        }

        private static int RequireLayer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0)
            {
                throw new System.InvalidOperationException("No layer named " + name + ".");
            }
            return layer;
        }

        private static void SaveSettings(string path)
        {
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath(path)[0]);
            AssetDatabase.SaveAssets();
        }
    }
}

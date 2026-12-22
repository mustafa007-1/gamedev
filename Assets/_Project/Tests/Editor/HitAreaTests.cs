using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Shots land where a creature is drawn: each enemy's hit area is a collider made from the creature's skinned mesh
/// in the pose it is drawn in, the hidden colliders of the old model only keep the body's physics and ragdoll, and
/// player shots can touch nothing else of an enemy.
/// </summary>
public class HitAreaTests
{
    private const string CreatureModelName = "Creature Model";
    private const int RayGrid = 64;               // rays per side of each view's grid
    private const int DrawnLayer = 31;            // an unused layer, so the two casts can't see each other
    private const float MinimumOverlap = 0.99f;   // hit area vs drawn creature, intersection over union
    private const float LongestPoseMilliseconds = 2f;   // main-thread time of one pose

    private static readonly string[] EnemyPrefabs =
    {
        "Assets/_Project/Content/Prefabs/Enemies/GroundMelee.prefab",
        "Assets/_Project/Content/Prefabs/Enemies/GroundShooterEnemy.prefab",
        "Assets/_Project/Content/Prefabs/Enemies/FlyingShooterEnemy.prefab",
        "Assets/_Project/Content/Prefabs/Enemies/FlyingSelfDestructingEnemy.prefab",
        "Assets/_Project/Content/Prefabs/Enemies/Boss.prefab",
    };

    private static readonly string[] PlayerProjectilePrefabs =
    {
        "Assets/_Project/Content/Prefabs/Projectiles/Player/PlayerPistolProjectile.prefab",
        "Assets/_Project/Content/Prefabs/Projectiles/Player/ShotGunIcicleProjectile.prefab",
        "Assets/_Project/Content/Prefabs/Projectiles/Player/LightningProjectile.prefab",
    };

    private static int ShotLayer => Layer(CreatureHitArea.PlayerProjectileLayerName);
    private static int AreaLayer => Layer(CreatureHitArea.HitAreaLayerName);

    [Test]
    public void Layers_HitAreaTouchesOnlyShotsAndExplosions()
    {
        int shot = ShotLayer;
        int area = AreaLayer;
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(shot, area), "player shots must reach the hit area");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(shot, Layer("Enemy")), "player shots must pass the old hidden body");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(area, Layer("Default")), "explosions are on Default");
        foreach (string other in new[] { "Player", "Environment", "Enemy", "Ignore Raycast" })
        {
            Assert.IsTrue(Physics.GetIgnoreLayerCollision(area, Layer(other)), "the hit area must not touch " + other);
        }
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(area, area));
        foreach (string other in new[] { "Default", "Player", "Environment", "Ignore Raycast" })
        {
            Assert.IsFalse(Physics.GetIgnoreLayerCollision(shot, Layer(other)), "player shots still meet " + other);
        }
    }

    [TestCaseSource(nameof(PlayerProjectilePrefabs))]
    public void PlayerProjectile_IsOnTheShotLayer(string path)
    {
        foreach (Collider collider in Load(path).GetComponentsInChildren<Collider>(true))
        {
            Assert.AreEqual(ShotLayer, collider.gameObject.layer, path + ": '" + collider.name + "' is not on the shot layer");
        }
    }

    [TestCaseSource(nameof(EnemyPrefabs))]
    public void Enemy_OldBodyCannotBeShot(string path)
    {
        GameObject prefab = Load(path);
        foreach (Collider collider in prefab.GetComponentsInChildren<Collider>(true))
        {
            if (!collider.isTrigger && !HasAncestor(collider.transform, CreatureModelName))
            {
                Assert.IsTrue(Physics.GetIgnoreLayerCollision(ShotLayer, collider.gameObject.layer),
                    path + ": a shot still hits the hidden collider '" + collider.name + "'");
            }
        }
    }

    [TestCaseSource(nameof(EnemyPrefabs))]
    public void Enemy_HitAreaDamagesTheEnemyAndStaysOutOfTheRagdoll(string path)
    {
        GameObject prefab = Load(path);
        Health health = prefab.GetComponentInChildren<Health>(true);
        CreatureHitArea area = prefab.GetComponentInChildren<CreatureHitArea>(true);
        Assert.IsNotNull(area, path + ": no hit area");
        Assert.AreSame(health, area.owner, path);
        Assert.IsTrue(HasAncestor(area.transform, CreatureModelName), path);
        Rigidbody body = area.GetComponent<Rigidbody>();
        Assert.IsTrue(body != null && body.isKinematic && !body.useGravity, path + ": the hit area needs its own kinematic body");

        Assert.IsNotNull(area.skin, path);
        Assert.IsNotNull(area.surface, path);
        Assert.AreSame(area.skin.transform, area.surface.transform.parent, path + ": the surface must share the skin's space");
        Assert.IsTrue(!area.surface.convex && !area.surface.isTrigger && area.surface.enabled, path);
        Assert.AreEqual(AreaLayer, area.surface.gameObject.layer, path);
        Assert.AreEqual(1, area.GetComponentsInChildren<Collider>(true).Length, path + ": the surface is the only hit area collider");
        Assert.AreSame(health, Health.FindFor(area.surface), path + ": a hit on the creature damages nothing");

        RagdollHandler ragdoll = prefab.GetComponentInChildren<RagdollHandler>(true);
        if (ragdoll != null && ragdoll.ragdollAnimator != null)
        {
            Assert.IsFalse(area.transform.IsChildOf(ragdoll.ragdollAnimator.transform),
                path + ": the ragdoll would give the hit area a rigidbody");
        }
    }

    [Test]
    public void SweptStep_PassesTheOldBodyAndStopsAtTheHitArea()
    {
        var shot = new GameObject("Shot") { layer = ShotLayer };
        var enemy = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var areaRoot = new GameObject("Model");
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            Projectile projectile = shot.AddComponent<Projectile>();
            enemy.layer = Layer("Enemy");                                // the old hidden body
            enemy.transform.position = new Vector3(0f, 0f, 2f);
            Health health = enemy.AddComponent<Health>();
            health.teamId = 1;
            areaRoot.AddComponent<Rigidbody>().isKinematic = true;
            areaRoot.AddComponent<CreatureHitArea>().owner = health;   // the model sits outside the Health's object
            part.layer = AreaLayer;
            part.transform.SetParent(areaRoot.transform, false);
            part.transform.position = new Vector3(0f, 0f, 5f);         // front face at z = 4.5
            Physics.SyncTransforms();

            Assert.AreEqual(4.5f, projectile.SweptStep(10f), 1e-3f);
        }
        finally
        {
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(enemy);
            Object.DestroyImmediate(areaRoot);
        }
    }

    [Test]
    public void MayTouch_OnlyPathsThatComeNearTheCreature()
    {
        var drawn = new Bounds(new Vector3(0f, 0f, 10f), Vector3.one * 2f);
        Assert.IsTrue(CreatureHitArea.MayTouch(drawn, Vector3.zero, new Vector3(0f, 0f, 20f), 0.1f), "passes through");
        Assert.IsTrue(CreatureHitArea.MayTouch(drawn, new Vector3(0f, 0f, 9.5f), new Vector3(0f, 0f, 9.6f), 0.1f), "inside");
        Assert.IsFalse(CreatureHitArea.MayTouch(drawn, Vector3.zero, new Vector3(0f, 0f, 3f), 0.1f), "stops short");
        Assert.IsFalse(CreatureHitArea.MayTouch(drawn, new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 20f), 0.1f), "passes wide");
    }

    /// <summary>
    /// Poses the creature mid-animation, skins its mesh into a reference collider (bone times bind pose, blended by
    /// weight, as it is drawn), and fires a grid of rays at both from the front, the side and above. A ray must hit
    /// the hit area exactly when it hits the drawn creature.
    /// </summary>
    [TestCaseSource(nameof(EnemyPrefabs))]
    public void Enemy_HitAreaMatchesTheCreatureOutline(string path)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load(path));
        var drawn = new GameObject("Drawn creature");
        var reference = new Mesh();
        try
        {
            instance.transform.position = new Vector3(0f, -500f, 0f);   // clear of anything else in the test scene
            Enemy enemy = instance.GetComponentInChildren<Enemy>(true);
            AnimationClip clip = ClipOf(enemy.animator, "Move");
            clip.SampleAnimation(enemy.animator.gameObject, clip.length * 0.4f);

            CreatureHitArea area = instance.GetComponentInChildren<CreatureHitArea>(true);
            area.BeginPose();                                           // once to warm up the job, then timed as in play:
            area.FinishPose();
            area.BeginPose();                                           // skinned here, cooked in the background
            var waited = System.Diagnostics.Stopwatch.StartNew();
            while (!area.PoseReady && waited.ElapsedMilliseconds < 2000)
            {
                System.Threading.Thread.Sleep(1);
            }
            Assert.IsTrue(area.PoseReady, path + ": the pose never finished cooking");
            area.FinishPose();
            SkinInWorld(area.skin, reference);
            drawn.layer = DrawnLayer;
            drawn.AddComponent<MeshCollider>().sharedMesh = reference;
            Physics.SyncTransforms();

            Bounds bounds = drawn.GetComponent<Collider>().bounds;
            var counts = new int[3]; // both, drawn only, hit area only
            foreach (Vector3 axis in new[] { Vector3.forward, Vector3.right, Vector3.down })
            {
                CastGrid(bounds, axis, counts);
            }
            float overlap = counts[0] / (float)Mathf.Max(1, counts[0] + counts[1] + counts[2]);
            string report = string.Format("{0}: overlap {1:P1} of {2} rays ({3} on the drawn creature only, {4} on the hit area only); posed with {5:F2} ms on the main thread",
                instance.name, overlap, counts[0] + counts[1] + counts[2], counts[1], counts[2], area.LastPoseMilliseconds);
            Debug.Log("[Hit areas] " + report);
            Assert.Greater(counts[0], 1000, report + ": too few rays met the creature to judge");
            Assert.GreaterOrEqual(overlap, MinimumOverlap, report);
            Assert.Less(area.LastPoseMilliseconds, LongestPoseMilliseconds, report);
        }
        finally
        {
            Object.DestroyImmediate(instance);
            Object.DestroyImmediate(drawn);
            Object.DestroyImmediate(reference);
        }
    }

    // The drawn creature in world space: each vertex moved by its bones, as linear blend skinning draws it.
    private static void SkinInWorld(SkinnedMeshRenderer skin, Mesh into)
    {
        Mesh mesh = skin.sharedMesh;
        Transform[] bones = skin.bones;
        Matrix4x4[] bindposes = mesh.bindposes;
        var skinning = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            skinning[i] = bones[i].localToWorldMatrix * bindposes[i];
        }
        Vector3[] vertices = mesh.vertices;
        BoneWeight[] weights = mesh.boneWeights;
        for (int v = 0; v < vertices.Length; v++)
        {
            BoneWeight w = weights[v];
            Vector3 p = vertices[v];
            vertices[v] = skinning[w.boneIndex0].MultiplyPoint3x4(p) * w.weight0 + skinning[w.boneIndex1].MultiplyPoint3x4(p) * w.weight1
                + skinning[w.boneIndex2].MultiplyPoint3x4(p) * w.weight2 + skinning[w.boneIndex3].MultiplyPoint3x4(p) * w.weight3;
        }
        into.indexFormat = mesh.indexFormat;
        into.vertices = vertices;
        into.triangles = mesh.triangles;
        into.RecalculateBounds();
    }

    private static void CastGrid(Bounds bounds, Vector3 axis, int[] counts)
    {
        Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.5f ? Vector3.forward : Vector3.up).normalized;
        Vector3 v = Vector3.Cross(axis, u).normalized;
        float reach = bounds.extents.magnitude * 1.2f;
        float spanU = Mathf.Abs(Vector3.Dot(bounds.size, u)) * 1.1f;
        float spanV = Mathf.Abs(Vector3.Dot(bounds.size, v)) * 1.1f;
        int areaMask = 1 << AreaLayer;
        for (int i = 0; i < RayGrid; i++)
        {
            for (int j = 0; j < RayGrid; j++)
            {
                Vector3 origin = bounds.center - axis * reach
                    + u * spanU * ((i + 0.5f) / RayGrid - 0.5f) + v * spanV * ((j + 0.5f) / RayGrid - 0.5f);
                bool onDrawn = Physics.Raycast(origin, axis, reach * 2f, 1 << DrawnLayer, QueryTriggerInteraction.Ignore);
                bool onArea = Physics.Raycast(origin, axis, reach * 2f, areaMask, QueryTriggerInteraction.Ignore);
                int index = onDrawn && onArea ? 0 : onDrawn ? 1 : onArea ? 2 : -1;
                if (index >= 0)
                {
                    counts[index]++;
                }
            }
        }
    }

    private static AnimationClip ClipOf(Animator animator, string stateName)
    {
        var controller = (UnityEditor.Animations.AnimatorController)animator.runtimeAnimatorController;
        foreach (UnityEditor.Animations.ChildAnimatorState child in controller.layers[0].stateMachine.states)
        {
            if (child.state.name == stateName)
            {
                return (AnimationClip)child.state.motion;
            }
        }
        Assert.Fail(animator.name + " has no " + stateName + " state");
        return null;
    }

    private static int Layer(string name)
    {
        int layer = LayerMask.NameToLayer(name);
        Assert.GreaterOrEqual(layer, 0, "no layer named " + name);
        return layer;
    }

    private static GameObject Load(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab, "missing prefab " + path);
        return prefab;
    }

    private static bool HasAncestor(Transform start, string name)
    {
        for (Transform current = start; current != null; current = current.parent)
        {
            if (current.name == name)
            {
                return true;
            }
        }
        return false;
    }
}

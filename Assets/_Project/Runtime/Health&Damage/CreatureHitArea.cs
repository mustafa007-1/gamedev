using System.Collections.Generic;
using Unity.Jobs;
using UnityEngine;

/// <summary>
/// The hit area of an animated creature: a collider made from the creature's own skinned mesh in the pose it is
/// drawn in, so a shot lands exactly where the creature is seen.
/// Posing has two costs: skinning the mesh (a fraction of a millisecond, on the main thread) and preparing it for the
/// physics engine (a few milliseconds, done in a background job). So the hit area is re-posed only while a player
/// shot is heading for the creature (see PrepareAlong), a few physics steps before it can arrive; the new pose takes
/// over as soon as its job is done.
/// The collider sits on its own kinematic body, which keeps it out of the enemy's physics and ragdoll, and on a layer
/// that only player shots and explosions meet. Built by the creature model tool (Tools > Creature Models).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CreatureHitArea : MonoBehaviour
{
    /// <summary>The layer of the hit area's collider.</summary>
    public const string HitAreaLayerName = "EnemyHitArea";
    /// <summary>The layer of the player's shots, which pass the old hidden body and meet the hit area.</summary>
    public const string PlayerProjectileLayerName = "PlayerProjectile";
    /// <summary>The cooking the surface uses; a pose cooked with other options would be cooked again on the main thread.</summary>
    public const MeshColliderCookingOptions Cooking = MeshColliderCookingOptions.UseFastMidphase;

    private const float BoundsMargin = 0.25f; // the drawn bounds grow by this share, for limbs that swing out of them

    [Tooltip("The health that a hit on this creature damages; the model is not always below that object")]
    public Health owner = null;
    [Tooltip("The creature's skinned mesh; the pose it is drawn in is the hit area")]
    public SkinnedMeshRenderer skin = null;
    [Tooltip("The collider that takes the posed mesh; it sits on the skin's object, so it shares its space")]
    public MeshCollider surface = null;

    private static readonly List<CreatureHitArea> Present = new List<CreatureHitArea>();

    private Mesh shown;      // on the collider
    private Mesh preparing;  // being cooked for the next pose
    private JobHandle cooking;
    private bool isCooking;

    private struct CookJob : IJob
    {
        public EntityId MeshId;

        public void Execute()
        {
            Physics.BakeMesh(MeshId, false, Cooking);
        }
    }

    /// <summary>Whether a pose begun in the background is cooked and waiting to take over.</summary>
    public bool PoseReady => isCooking && cooking.IsCompleted;

    /// <summary>How long the last pose kept the main thread, in milliseconds; for checking the cost.</summary>
    public float LastPoseMilliseconds { get; private set; }

    private void Awake()
    {
        Pose();
    }

    private void OnEnable()
    {
        Present.Add(this);
    }

    private void OnDisable()
    {
        Present.Remove(this);
    }

    private void FixedUpdate()
    {
        if (isCooking && cooking.IsCompleted)
        {
            FinishPose();
        }
    }

    private void OnDestroy()
    {
        if (isCooking)
        {
            cooking.Complete();
            isCooking = false;
        }
        if (shown != null)
        {
            Destroy(shown);
        }
        if (preparing != null)
        {
            Destroy(preparing);
        }
    }

    /// <summary>Poses the hit area as the creature is drawn right now, cooking it on the spot.</summary>
    public void Pose()
    {
        if (!CanPose())
        {
            return;
        }
        if (isCooking)
        {
            cooking.Complete();
            isCooking = false;
        }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        skin.BakeMesh(preparing, true);
        Show();
        LastPoseMilliseconds = (float)clock.Elapsed.TotalMilliseconds;
    }

    /// <summary>
    /// Starts posing the hit area as the creature is drawn right now: skins the mesh and cooks it in a background
    /// job. Does nothing while an earlier pose is still cooking; that one takes over first.
    /// </summary>
    public void BeginPose()
    {
        if (isCooking || !CanPose())
        {
            return;
        }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        skin.BakeMesh(preparing, true);
        cooking = new CookJob { MeshId = preparing.GetEntityId() }.Schedule();
        JobHandle.ScheduleBatchedJobs();
        isCooking = true;
        LastPoseMilliseconds = (float)clock.Elapsed.TotalMilliseconds;
    }

    /// <summary>Puts a cooked pose on the collider, waiting for its job if it is not done yet.</summary>
    public void FinishPose()
    {
        if (!isCooking)
        {
            return;
        }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        cooking.Complete();
        isCooking = false;
        Show();
        LastPoseMilliseconds += (float)clock.Elapsed.TotalMilliseconds;
    }

    private bool CanPose()
    {
        if (skin == null || surface == null)
        {
            return false;
        }
        if (preparing == null)
        {
            shown = NewPoseMesh();
            preparing = NewPoseMesh();
        }
        return true;
    }

    private Mesh NewPoseMesh()
    {
        var mesh = new Mesh { name = skin.name + " (posed hit area)" };
        mesh.MarkDynamic();
        return mesh;
    }

    // The prepared pose goes on the collider (cooked already when it came from a job), and the old one is reused.
    private void Show()
    {
        surface.cookingOptions = Cooking;
        surface.sharedMesh = preparing;
        Mesh previous = shown;
        shown = preparing;
        preparing = previous;
    }

    /// <summary>
    /// Starts posing every creature that a shot moving from one point to another, with the given reach, may touch.
    /// Called by a shot with a path a few physics steps long, so the pose is ready when it arrives.
    /// </summary>
    public static void PrepareAlong(Vector3 from, Vector3 to, float reach)
    {
        for (int i = 0; i < Present.Count; i++)
        {
            CreatureHitArea area = Present[i];
            if (area.skin != null && MayTouch(area.skin.bounds, from, to, reach))
            {
                area.BeginPose();
            }
        }
    }

    /// <summary>Whether a path from one point to another, with the given reach, comes near these drawn bounds.</summary>
    public static bool MayTouch(Bounds drawn, Vector3 from, Vector3 to, float reach)
    {
        drawn.Expand(drawn.size.magnitude * BoundsMargin + reach * 2f);
        if (drawn.Contains(from) || drawn.Contains(to))
        {
            return true;
        }
        Vector3 path = to - from;
        float length = path.magnitude;
        return length > 0f && drawn.IntersectRay(new Ray(from, path / length), out float distance) && distance <= length;
    }
}

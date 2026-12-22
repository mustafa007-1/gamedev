using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A class to make projectiles move
/// </summary>
public class Projectile : MonoBehaviour
{
    private const int SweepBufferSize = 16;
    private const float PoseLeadSteps = 4f; // how many steps ahead a shot asks creatures to take their drawn pose

    private Rigidbody projectileRigidbody;
    private Damage damage;
    private Health lastSweptTarget;
    private readonly RaycastHit[] sweepHits = new RaycastHit[SweepBufferSize];
    private int? touchableLayers;
    private bool reachesHitAreas;
    private float ownReach;

    /// <summary>The layers that objects on this layer collide with, from the project's layer collision matrix.</summary>
    public static int LayersTouchedBy(int layer)
    {
        int mask = 0;
        for (int other = 0; other < 32; other++)
        {
            if (!Physics.GetIgnoreLayerCollision(layer, other))
            {
                mask |= 1 << other;
            }
        }
        return mask;
    }

    // The speed of this projectile in units per second
    [Tooltip("The distance this projectile will move each second.")]
    public float projectileSpeed = 3.0f;
    
    /// <summary>
    /// Description:
    /// Sets up the projectile's rigidbody for swept collision detection
    /// Input:
    /// none
    /// Return:
    /// void (no return)
    /// </summary>
    private void Awake()
    {
        projectileRigidbody = GetComponent<Rigidbody>();
        damage = GetComponent<Damage>();
        if (projectileRigidbody != null)
        {
            projectileRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            projectileRigidbody.collisionDetectionMode = projectileRigidbody.isKinematic
                ? CollisionDetectionMode.ContinuousSpeculative
                : CollisionDetectionMode.ContinuousDynamic;
        }
    }

    /// <summary>
    /// Description:
    /// During the physics step, move the projectile in the direction it is heading
    /// Input: 
    /// none
    /// Return: 
    /// void (no return)
    /// </summary>
    protected virtual void FixedUpdate()
    {
        float step = SweptStep(projectileSpeed * Time.fixedDeltaTime);
        Vector3 desiredPosition = transform.position + transform.forward * step;
        if (projectileRigidbody != null)
        {
            projectileRigidbody.MovePosition(desiredPosition);
        }
        else
        {
            transform.position = desiredPosition;
        }
    }

    /// <summary>
    /// A fast shot moves further than its own size in one physics step, and trigger colliders get
    /// no continuous collision, so it could jump past a target between two steps. Cast ahead and
    /// shorten the step to the first target it can damage, so its trigger overlaps that target
    /// and Damage runs. Walls and team-mates are not targets, so they behave as before. Only layers this shot can
    /// touch are swept, so a player shot looks past an enemy's hidden body to the creature's hit area.
    /// </summary>
    public float SweptStep(float step)
    {
        if (touchableLayers == null)
        {
            touchableLayers = LayersTouchedBy(gameObject.layer) & Physics.DefaultRaycastLayers;
            int hitAreaLayer = LayerMask.NameToLayer(CreatureHitArea.HitAreaLayerName);
            reachesHitAreas = hitAreaLayer >= 0 && (touchableLayers.Value & (1 << hitAreaLayer)) != 0;
            Collider own = GetComponentInChildren<Collider>();
            ownReach = own != null ? own.bounds.extents.magnitude : 0f;
        }
        if (reachesHitAreas)
        {
            // Creatures this shot may reach in the next few steps start taking the pose they are drawn in, so the
            // sweep and the hit are exact when it gets there.
            CreatureHitArea.PrepareAlong(transform.position, transform.position + transform.forward * (step * PoseLeadSteps), ownReach);
        }
        int count = Physics.RaycastNonAlloc(transform.position, transform.forward, sweepHits, step,
            touchableLayers.Value, QueryTriggerInteraction.Ignore);
        float nearest = step;
        Health nearestTarget = null;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = sweepHits[i];
            if (hit.distance >= nearest || hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }
            Health target = Health.FindFor(hit.collider);
            if (target == null || target == lastSweptTarget || (damage != null && target.teamId == damage.teamId))
            {
                continue;
            }
            nearest = hit.distance;
            nearestTarget = target;
        }
        if (nearestTarget != null)
        {
            lastSweptTarget = nearestTarget; // a shot that pierces is not stopped by the same target twice
        }
        return nearest;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A class to make projectiles move
/// </summary>
public class Projectile : MonoBehaviour
{
    private const int SweepBufferSize = 16;

    private Rigidbody projectileRigidbody;
    private Damage damage;
    private Health lastSweptTarget;
    private readonly RaycastHit[] sweepHits = new RaycastHit[SweepBufferSize];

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
    /// and Damage runs. Walls and team-mates are not targets, so they behave as before.
    /// </summary>
    public float SweptStep(float step)
    {
        int count = Physics.RaycastNonAlloc(transform.position, transform.forward, sweepHits, step,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearest = step;
        Health nearestTarget = null;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = sweepHits[i];
            if (hit.distance >= nearest || hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }
            Health target = hit.collider.GetComponentInParent<Health>();
            if (target == null && hit.rigidbody != null)
            {
                target = hit.rigidbody.GetComponent<Health>();
            }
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

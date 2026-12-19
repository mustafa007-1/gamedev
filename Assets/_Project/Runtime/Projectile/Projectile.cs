using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A class to make projectiles move
/// </summary>
public class Projectile : MonoBehaviour
{
    private Rigidbody projectileRigidbody;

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
        if (projectileRigidbody != null)
        {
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
        Vector3 desiredPosition = transform.position + transform.forward * projectileSpeed * Time.fixedDeltaTime;
        if (projectileRigidbody != null)
        {
            projectileRigidbody.MovePosition(desiredPosition);
        }
        else
        {
            transform.position = desiredPosition;
        }
    }
}

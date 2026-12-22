using UnityEngine;

/// <summary>Speed easing for the player: how fast the velocity moves toward the input.</summary>
public static class MovementMath
{
    /// <summary>
    /// Moves current toward target at a rate that takes timeToFullSpeed seconds to go from
    /// standing to maxSpeed. A time of 0 or less snaps straight to the target.
    /// </summary>
    public static Vector3 Accelerate(Vector3 current, Vector3 target, float maxSpeed, float timeToFullSpeed, float deltaTime)
    {
        if (timeToFullSpeed <= 0f || maxSpeed <= 0f)
        {
            return target;
        }
        return Vector3.MoveTowards(current, target, maxSpeed / timeToFullSpeed * deltaTime);
    }
}

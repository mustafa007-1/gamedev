using NUnit.Framework;
using UnityEngine;

/// <summary>Look, movement easing and projectile sweep: the smoothness changes.</summary>
public class GameplayTests
{
    [Test]
    public void MouseLook_DoesNotDependOnFrameRate()
    {
        float at60 = LookMath.Degrees(12f, true, 5f, 1f, 1f / 60f);
        float at240 = LookMath.Degrees(12f, true, 5f, 1f, 1f / 240f);
        Assert.AreEqual(at60, at240, 1e-6f);
    }

    [Test]
    public void MouseLook_MatchesTheOldFeelAt60Fps()
    {
        float old = 12f * 5f * 1f * (1f / 60f); // the previous formula, input x speed x sensitivity x deltaTime
        Assert.AreEqual(old, LookMath.Degrees(12f, true, 5f, 1f, 1f / 60f), 1e-6f);
    }

    [Test]
    public void StickLook_IsARatePerSecond()
    {
        float oneSecondInSteps = 0f;
        for (int i = 0; i < 120; i++)
        {
            oneSecondInSteps += LookMath.Degrees(3f, false, 5f, 1f, 1f / 120f);
        }
        Assert.AreEqual(120f, oneSecondInSteps, 0.01f);
    }

    [Test]
    public void Accelerate_ReachesFullSpeedInTheGivenTime()
    {
        Vector3 velocity = Vector3.zero;
        Vector3 target = new Vector3(20f, 0f, 0f);
        for (int i = 0; i < 8; i++)
        {
            velocity = MovementMath.Accelerate(velocity, target, 20f, 0.08f, 0.01f);
        }
        Assert.AreEqual(20f, velocity.x, 1e-4f);
        Assert.Less(MovementMath.Accelerate(Vector3.zero, target, 20f, 0.08f, 0.01f).x, 20f);
    }

    [Test]
    public void Accelerate_WithNoTime_Snaps()
    {
        Vector3 target = new Vector3(0f, 0f, 7f);
        Assert.AreEqual(target, MovementMath.Accelerate(Vector3.zero, target, 7f, 0f, 0.016f));
    }

    [Test]
    public void SweptStep_StopsAtATargetButNotAtAWall()
    {
        var shot = new GameObject("Shot");
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            Projectile projectile = shot.AddComponent<Projectile>();
            wall.transform.position = new Vector3(0f, 0f, 2f);          // no Health: shots pass as before
            target.transform.position = new Vector3(0f, 0f, 5f);        // front face at z = 4.5
            target.AddComponent<Health>();
            Physics.SyncTransforms();

            Assert.AreEqual(4.5f, projectile.SweptStep(10f), 1e-3f);
            Object.DestroyImmediate(target);
            Physics.SyncTransforms();
            Assert.AreEqual(10f, projectile.SweptStep(10f), 1e-3f);
        }
        finally
        {
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(wall);
            if (target != null)
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}

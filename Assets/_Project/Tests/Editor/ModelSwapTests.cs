using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// The swapped-in models (Quaternius creatures, Kenney blasters): enemies drive their new animator, the death
/// animation is wired, and no part of an old model can draw, not even one an old animation switches back on.
/// </summary>
public class ModelSwapTests
{
    private const string CreatureModelName = "Creature Model";
    private const string BlasterModelName = "Blaster Model";

    private static readonly string[] EnemyPrefabs =
    {
        "Assets/_Project/Content/Prefabs/Enemies/GroundMelee.prefab",
        "Assets/_Project/Content/Prefabs/Enemies/GroundShooterEnemy.prefab",
        "Assets/_Project/Content/Prefabs/Enemies/FlyingShooterEnemy.prefab",
        "Assets/_Project/Content/Prefabs/Enemies/FlyingSelfDestructingEnemy.prefab",
        "Assets/_Project/Content/Prefabs/Enemies/Boss.prefab",
    };

    private static readonly string[] GunPrefabs =
    {
        "Assets/_Project/Content/Prefabs/Guns/Pistols/Main/PlayerPistol.prefab",
        "Assets/_Project/Content/Prefabs/Guns/Shotguns/Main/Shotgun_C.prefab",
        "Assets/_Project/Content/Prefabs/Guns/ElectroGun/Electro Gun.prefab",
    };

    [TestCaseSource(nameof(EnemyPrefabs))]
    public void Enemy_AnimatorHasEveryBooleanItsEnemySets(string path)
    {
        Enemy enemy = Load(path).GetComponentInChildren<Enemy>(true);
        HashSet<string> parameters = ParametersOf(enemy.animator);
        foreach (string name in new[] { enemy.idleBooleanName, enemy.moveBooleanName, enemy.attackBooleanName })
        {
            Assert.IsFalse(string.IsNullOrEmpty(name), path + ": a blank boolean name leaves the creature stuck in one animation");
            Assert.IsTrue(parameters.Contains(name), path + ": the controller has no '" + name + "' boolean");
        }
    }

    [TestCaseSource(nameof(EnemyPrefabs))]
    public void Enemy_EveryStateHasAClipAndDeathIsReachable(string path)
    {
        Enemy enemy = Load(path).GetComponentInChildren<Enemy>(true);
        var controller = (AnimatorController)enemy.animator.runtimeAnimatorController;
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        var states = new HashSet<string>();
        foreach (ChildAnimatorState child in machine.states)
        {
            Assert.IsNotNull(child.state.motion, path + ": state '" + child.state.name + "' has no clip");
            states.Add(child.state.name);
        }
        CollectionAssert.IsSubsetOf(new[] { "Idle", "Move", "Attack", "Death" }, states, path);

        RagdollHandler ragdoll = Load(path).GetComponentInChildren<RagdollHandler>(true);
        Assert.IsNotNull(ragdoll, path);
        bool deathReachable = false;
        foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
        {
            foreach (AnimatorCondition condition in transition.conditions)
            {
                deathReachable |= transition.destinationState != null && transition.destinationState.name == "Death"
                    && condition.mode == AnimatorConditionMode.If && condition.parameter == ragdoll.deathBoolName;
            }
        }
        Assert.IsTrue(deathReachable, path + ": nothing leads to the Death state when '" + ragdoll.deathBoolName + "' is set");
    }

    [TestCaseSource(nameof(EnemyPrefabs))]
    public void Enemy_DeathAnimationPlaysOnTheNewModel(string path)
    {
        GameObject prefab = Load(path);
        Enemy enemy = prefab.GetComponentInChildren<Enemy>(true);
        RagdollHandler ragdoll = prefab.GetComponentInChildren<RagdollHandler>(true);
        Assert.IsNotNull(ragdoll, path);
        Assert.AreSame(enemy.animator, ragdoll.deathAnimator, path);
        Assert.IsTrue(ParametersOf(ragdoll.deathAnimator).Contains(ragdoll.deathBoolName), path);
        Assert.IsTrue(HasAncestor(enemy.animator.transform, CreatureModelName), path + ": the animator is not on the new model");
    }

    [TestCaseSource(nameof(EnemyPrefabs))]
    public void Enemy_NoOldMeshCanDraw(string path)
    {
        AssertOnlyNewModelDraws(Load(path), CreatureModelName, null);
    }

    [TestCaseSource(nameof(GunPrefabs))]
    public void Gun_NoOldMeshCanDraw(string path)
    {
        GameObject prefab = Load(path);
        Gun gun = prefab.GetComponentInChildren<Gun>(true);
        Assert.IsNotNull(gun, path);
        AssertOnlyNewModelDraws(prefab, BlasterModelName, gun.fireLocationTransform);
    }

    /// <summary>
    /// Outside the new model (and the muzzle effects) no mesh renderer may be on, and no animator may key the
    /// "enabled" flag of a renderer that is still there, or the old mesh reappears in play.
    /// </summary>
    private static void AssertOnlyNewModelDraws(GameObject root, string modelName, Transform effects)
    {
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (IsOld(renderer.transform, modelName, effects) && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer))
            {
                Assert.IsFalse(renderer.enabled, root.name + ": old mesh '" + renderer.name + "' still draws");
            }
        }

        foreach (Animator animator in root.GetComponentsInChildren<Animator>(true))
        {
            if (animator.runtimeAnimatorController == null || HasAncestor(animator.transform, modelName))
            {
                continue;
            }
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
                {
                    if (binding.propertyName != "m_Enabled" || !typeof(Renderer).IsAssignableFrom(binding.type))
                    {
                        continue;
                    }
                    Transform animated = binding.path.Length == 0 ? animator.transform : animator.transform.Find(binding.path);
                    bool keepsRenderer = animated != null && animated.GetComponent<Renderer>() != null;
                    Assert.IsFalse(keepsRenderer && IsOld(animated, modelName, effects),
                        root.name + ": clip '" + clip.name + "' switches old mesh '" + binding.path + "' back on");
                }
            }
        }
    }

    private static bool IsOld(Transform transform, string modelName, Transform effects)
    {
        bool isEffect = effects != null && transform.IsChildOf(effects);
        return !isEffect && !HasAncestor(transform, modelName);
    }

    private static GameObject Load(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab, "missing prefab " + path);
        return prefab;
    }

    private static HashSet<string> ParametersOf(Animator animator)
    {
        Assert.IsNotNull(animator, "no animator");
        var controller = animator.runtimeAnimatorController as AnimatorController;
        Assert.IsNotNull(controller, animator.name + " has no animator controller");
        var names = new HashSet<string>();
        foreach (AnimatorControllerParameter parameter in controller.parameters)
        {
            names.Add(parameter.name);
        }
        return names;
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

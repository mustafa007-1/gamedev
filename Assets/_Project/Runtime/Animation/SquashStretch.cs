using UnityEngine;

/// <summary>
/// Squash and stretch in the style of feature animation: a springy, volume-preserving wobble on scale.
/// Squashes when its Health takes damage, and can pop in with an overshoot when it is enabled.
/// Put it on an object's root; it deforms the "deform target" (ideally the visible model, so colliders keep their size).
/// </summary>
[DisallowMultipleComponent]
public class SquashStretch : MonoBehaviour
{
    // Limits keep a big hit from turning the model inside out or paper thin.
    private const float MinDeformation = -0.6f;
    private const float MaxDeformation = 0.8f;
    // Longest frame step the spring takes; stops it exploding after a hitch.
    private const float MaxStep = 1f / 30f;

    [Header("Spring")]
    [Tooltip("How stiff the wobble is. Higher snaps back faster.")]
    [SerializeField] private float stiffness = 180f;
    [Tooltip("How quickly the wobble settles. 0 wobbles forever, 1 settles with no overshoot.")]
    [Range(0f, 1f)]
    [SerializeField] private float dampingRatio = 0.3f;

    [Header("Reactions")]
    [Tooltip("How much to squash when the attached Health takes damage (0.3 = 30% flatter).")]
    [SerializeField] private float hitSquash = 0.3f;
    [Tooltip("Grow from nothing with a little overshoot when this object is enabled or spawned.")]
    [SerializeField] private bool popInOnEnable = true;
    [Tooltip("How long the pop-in takes, in seconds.")]
    [SerializeField] private float popInDuration = 0.35f;

    [Header("Target")]
    [Tooltip("The transform to deform. Leave empty to deform this object.")]
    [SerializeField] private Transform deformTarget = null;

    private Vector3 restScale;
    private float deformation; // positive = stretched tall, negative = squashed flat
    private float deformationVelocity;
    private float popInStartTime = float.NegativeInfinity;
    private Health health;

    /// <summary>Sets which transform is deformed. Used by the editor setup tool.</summary>
    public void SetDeformTarget(Transform target)
    {
        deformTarget = target;
    }

    /// <summary>
    /// Kicks the spring. Negative amounts squash, positive amounts stretch; the spring then overshoots and settles.
    /// </summary>
    public void Punch(float amount)
    {
        deformation = Mathf.Clamp(deformation + amount, MinDeformation, MaxDeformation);
    }

    private void Awake()
    {
        if (deformTarget == null)
        {
            deformTarget = transform;
        }
        restScale = deformTarget.localScale;
        health = GetComponentInParent<Health>();
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.eventsOnDamaged.AddListener(OnDamaged);
        }
        if (popInOnEnable && popInDuration > 0f)
        {
            popInStartTime = Time.time;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.eventsOnDamaged.RemoveListener(OnDamaged);
        }
        deformation = 0f;
        deformationVelocity = 0f;
        if (deformTarget != null)
        {
            deformTarget.localScale = restScale;
        }
    }

    private void OnDamaged()
    {
        Punch(-hitSquash);
    }

    private void LateUpdate()
    {
        StepSpring(Mathf.Min(Time.deltaTime, MaxStep));

        // Volume preserving: when the height grows, the width shrinks to match.
        float height = 1f + deformation;
        float width = 1f / Mathf.Sqrt(height);
        float pop = PopInScale();
        deformTarget.localScale = new Vector3(restScale.x * width, restScale.y * height, restScale.z * width) * pop;
    }

    private void StepSpring(float deltaTime)
    {
        float angularFrequency = Mathf.Sqrt(stiffness);
        float acceleration = -stiffness * deformation - 2f * dampingRatio * angularFrequency * deformationVelocity;
        deformationVelocity += acceleration * deltaTime;
        deformation = Mathf.Clamp(deformation + deformationVelocity * deltaTime, MinDeformation, MaxDeformation);
    }

    private float PopInScale()
    {
        float progress = (Time.time - popInStartTime) / popInDuration;
        if (progress >= 1f)
        {
            return 1f;
        }
        return EaseOutBack(Mathf.Clamp01(progress));
    }

    // Overshoots past 1 and settles back: the classic "pop" ease.
    private static float EaseOutBack(float t)
    {
        const float Overshoot = 1.70158f;
        float shifted = t - 1f;
        return 1f + (Overshoot + 1f) * shifted * shifted * shifted + Overshoot * shifted * shifted;
    }
}

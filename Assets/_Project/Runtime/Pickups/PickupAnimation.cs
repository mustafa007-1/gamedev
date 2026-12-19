using UnityEngine;

/// <summary>
/// Makes a pickup bob and spin. By default it bounces like a rubber ball: it squashes as it touches the bottom
/// of the bounce and stretches while it moves fast, in the style of a classic animated bouncing ball.
/// </summary>
public class PickupAnimation : MonoBehaviour
{
    // Share of the bounce, measured from the bottom, during which the pickup is squashed against the "floor".
    private const float ContactZone = 0.15f;

    [Tooltip("The height difference between the resting position of the object and it's maximum or minimum height.")]
    public float oscillationHeight = 0.5f;
    [Tooltip("The speed at which the object oscilates up and down.")]
    public float oscillationSpeed = 2.0f;
    [Tooltip("The speed at which the object rotates per second (in degrees)")]
    public float rotationSpeed = 90.0f;

    [Header("Animated Film Style")]
    [Tooltip("Bounce like a rubber ball. Turn off for the original smooth hover.")]
    public bool bounce = true;
    [Tooltip("How much the pickup squashes and stretches (0 = rigid, 0.2 = very rubbery).")]
    [Range(0f, 0.4f)]
    public float squashAmount = 0.15f;
    [Tooltip("Start each pickup at a different point in its bounce so pickups don't move in lockstep.")]
    public bool randomizePhase = true;

    // The starting position and scale of the object.
    private Vector3 startPosition;
    private Vector3 startScale;
    private float phaseOffset;

    private void Start()
    {
        startPosition = transform.localPosition;
        startScale = transform.localScale;
        phaseOffset = randomizePhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
    }

    private void LateUpdate()
    {
        float phase = Time.timeSinceLevelLoad * oscillationSpeed + phaseOffset;
        float offset;
        float deformation;

        if (bounce)
        {
            // |sin| has the same period as the original cosine hover but hits a hard "floor" at the bottom.
            float height01 = Mathf.Abs(Mathf.Sin(phase * 0.5f));
            float speed01 = Mathf.Abs(Mathf.Cos(phase * 0.5f));
            offset = (height01 * 2f - 1f) * oscillationHeight;

            float contact = 1f - Mathf.SmoothStep(0f, ContactZone, height01);
            deformation = Mathf.Lerp(speed01 * squashAmount * 0.5f, -squashAmount, contact);
        }
        else
        {
            offset = Mathf.Cos(phase) * oscillationHeight;
            deformation = Mathf.Sin(phase * 2f) * squashAmount * 0.25f; // gentle breathing
        }

        transform.localPosition = startPosition + Vector3.up * offset;
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

        // Volume preserving squash and stretch.
        float height = 1f + deformation;
        float width = 1f / Mathf.Sqrt(height);
        transform.localScale = new Vector3(startScale.x * width, startScale.y * height, startScale.z * width);
    }
}

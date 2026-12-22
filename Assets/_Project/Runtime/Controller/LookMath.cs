/// <summary>
/// Turns look input into degrees for one frame.
///
/// The Look action carries two kinds of value. The mouse gives a distance (pixels moved this
/// frame), which must not be scaled by frame time, or turning gets slower as the frame rate
/// rises and jerky when it varies. The gamepad stick gives a rate, which must be.
/// </summary>
public static class LookMath
{
    /// <summary>The look speeds in the scenes were tuned with a mouse at this frame rate.</summary>
    public const float ReferenceFrameRate = 60f;

    /// <summary>
    /// A full stick tilt (3 after the binding's scale) turns 3 x speed x this degrees a second:
    /// 120 degrees a second at the scenes' speed of 5.
    /// </summary>
    public const float StickTurnRate = 8f;

    public static float Degrees(float input, bool isPointerDelta, float speed, float sensitivity, float deltaTime)
    {
        if (isPointerDelta)
        {
            return input * speed * sensitivity / ReferenceFrameRate;
        }
        return input * speed * StickTurnRate * sensitivity * deltaTime;
    }
}

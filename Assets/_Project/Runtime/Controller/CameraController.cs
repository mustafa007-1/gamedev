using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// This class uses processed input from the input manager to control the vertical rotation of the camera
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("The camera to have control over")]
    public Camera controledCamera;
    [Tooltip("The speed at which the camera rotates to look up and down (calculated in degrees)")]
    public float rotationSpeed = 60f;
    [Tooltip("Whether or not to invert the look direction")]
    public bool invert = true;

    // The input manager to read input from
    private InputManager inputManager;

    /// <summary>
    /// Description:
    /// Standard Unity function called once before the first Update call
    /// Input:
    /// none
    /// Return:
    /// void (no return)
    /// </summary>
    void Start()
    {
        SetUpCamera();
        SetUpInputManager();
    }

    // Wait this many frames before starting to process the camera rotation
    int waitForFrames = 3;
    int framesWaited = 0;

    /// <summary>
    /// Description:
    /// Standard Unity function called once every frame
    /// Input:
    /// none
    /// Return:
    /// void (no return)
    /// </summary>
    void Update()
    {
        // Wait so many frames to avoid startup camera movement bug
        if (framesWaited <= waitForFrames)
        {
            framesWaited += 1;
            return;
        }
        ProcessRotation();
    }

    /// <summary>
    /// Description:
    /// Sets up the camera component if not already donw
    /// Input:
    /// none
    /// Return:
    /// void (no return)
    /// </summary>
    void SetUpCamera()
    {
        if (controledCamera == null)
        {
            controledCamera = GetComponent<Camera>();
        }
    }

    /// <summary>
    /// Description:
    /// Gets the input manager from the scene
    /// Input:
    /// none
    /// Return:
    /// void (no return)
    /// </summary>
    void SetUpInputManager()
    {
        inputManager = FindFirstObjectByType<InputManager>();
    }

    /// <summary>
    /// Description:
    /// Process the vertical look input to rotate the player accordingly
    /// Input:
    /// none
    /// Return:
    /// void (no return)
    /// </summary>
    void ProcessRotation()
    {
        float verticalLookInput = inputManager.verticalLookAxis;
        Vector3 cameraRotation = controledCamera.transform.rotation.eulerAngles;
        // Pitch as a signed angle (-90 up .. 90 down), so a large mouse jump can't wrap past the clamp.
        float pitch = Mathf.DeltaAngle(0f, cameraRotation.x);
        float lookStep = LookMath.Degrees(verticalLookInput, inputManager.lookIsPointerDelta, rotationSpeed,
            GameSettings.Sensitivity, Time.deltaTime);
        // The settings screen flips whatever direction this camera was set up with.
        if (invert != GameSettings.InvertY)
        {
            pitch -= lookStep;
        }
        else
        {
            pitch += lookStep;
        }
        float newXRotation = Mathf.Clamp(pitch, -90f, 90f);
        controledCamera.transform.rotation = Quaternion.Euler(new Vector3(newXRotation, cameraRotation.y, cameraRotation.z));
    }
}

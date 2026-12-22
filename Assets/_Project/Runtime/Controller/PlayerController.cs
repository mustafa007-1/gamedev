using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// This class handles the movement of the player with given input from the input manager
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("The speed at which the player moves")]
    public float moveSpeed = 2f;
    [Tooltip("The speed at which the player can look around (calculated in degrees)")]
    public float lookSpeed = 60f;
    [Tooltip("The strength with which the player can jump")]
    public float jumpPower = 8f;
    [Tooltip("The strength of the gravity")]
    public float gravity = 9.81f;
    [Tooltip("Seconds to reach full speed, or to stop, on the ground. 0 is instant.")]
    public float groundAccelerationTime = 0.08f;
    [Tooltip("Seconds to reach full speed, or to stop, in the air. 0 is instant.")]
    public float airAccelerationTime = 0.1f;

    [Header("Jump Timing")]
    public float jumpTimeLeniency = 0.1f;
    public float timeToStopBeingLenient = 0;


    [Header("Required References")]
    [Tooltip("The player shooter script that fires projectiles")]
    public Shooter playerShooter;
    public Health playerHealth;
    public List<GameObject> disableWhileDead;
    bool doubleJumpAvailable = false;

    // the character controller component on the player
    private CharacterController controller;

    private InputManager inputManager;


    void Start()
    {
        SetupChracterController();
        SetupInputManager();
    }


    private void SetupChracterController()
    {
        controller = GetComponent<CharacterController>();
        if (controller == null)
        {
            Debug.LogError("The player controller script does not have a character controller on the same game object");
        }
    }

    void SetupInputManager()
    {
        inputManager = InputManager.instance;
    }


    void Update()
    {
        // disabling player when dead
        if (playerHealth.currentHealth <= 0)
        {
            foreach (GameObject inGameObject in disableWhileDead)
            {
                inGameObject.SetActive(false);
            }
            moveDirection = Vector3.zero; // respawn standing still
            return;
        }
        else
        {
            foreach (GameObject inGameObject in disableWhileDead)
            {
                inGameObject.SetActive(true);
            }

        }

        processMovement();
        processRotation();
    }

    Vector3 moveDirection;

    void processMovement()
    {
        // get input from the input manager
        float LeftRightInput = inputManager.horizontalMoveAxis;
        float BackwardForwardInput = inputManager.verticalMoveAxis;
        bool jumpPressed = inputManager.jumpPressed;

        // Ease the horizontal speed toward the input instead of snapping to it: starts and
        // stops ramp over a few frames on the ground and carry more momentum in the air.
        Vector3 targetHorizontal = transform.TransformDirection(new Vector3(LeftRightInput, 0f, BackwardForwardInput)) * moveSpeed;
        float accelerationTime = controller.isGrounded ? groundAccelerationTime : airAccelerationTime;
        Vector3 horizontal = MovementMath.Accelerate(new Vector3(moveDirection.x, 0f, moveDirection.z), targetHorizontal,
            moveSpeed, accelerationTime, Time.deltaTime);
        moveDirection.x = horizontal.x;
        moveDirection.z = horizontal.z;

        // handle the control of the player while it is on the ground
        if (controller.isGrounded)
        {
            doubleJumpAvailable = true;
            timeToStopBeingLenient = Time.time + jumpTimeLeniency;
            moveDirection.y = 0f;

            if (jumpPressed)
            {
                moveDirection.y = jumpPower;
            }
        }
        else
        {
            if (jumpPressed && Time.time < timeToStopBeingLenient)
            {
                moveDirection.y = jumpPower;
            }

           else if (jumpPressed && doubleJumpAvailable)
            {
                moveDirection.y = jumpPower;
                doubleJumpAvailable = false;
            }
        }

        if (controller.isGrounded && moveDirection.y < 0)
        {
            moveDirection.y = -0.3f;
        }


        moveDirection.y -=  gravity * Time.deltaTime;

        controller.Move(moveDirection * Time.deltaTime);
        // Keep only the speed the controller really moved at, so running into a wall doesn't store speed into it.
        if (Time.deltaTime > 0f)
        {
            Vector3 actual = controller.velocity;
            moveDirection.x = actual.x;
            moveDirection.z = actual.z;
        }
    }

    void processRotation()
    {
        float horizontalLookInput = inputManager.horizontalLookAxis;
        Vector3 playerRotation = transform.rotation.eulerAngles;
        float turn = LookMath.Degrees(horizontalLookInput, inputManager.lookIsPointerDelta, lookSpeed,
            GameSettings.Sensitivity, Time.deltaTime);
        transform.rotation = Quaternion.Euler(new Vector3(playerRotation.x, playerRotation.y + turn, playerRotation.z));
    }
}

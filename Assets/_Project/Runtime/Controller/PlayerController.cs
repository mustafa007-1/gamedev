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

        // handle the control of the player while it is on the ground
        if (controller.isGrounded)
        {
            doubleJumpAvailable = true;
            timeToStopBeingLenient = Time.time + jumpTimeLeniency;


            // set the movement direction to be the received input. Set y to 0 as we are on the ground
             moveDirection = new Vector3(LeftRightInput, 0, BackwardForwardInput);
            // set the move direction in relation to the transform
            moveDirection = transform.TransformDirection(moveDirection);
            moveDirection = moveDirection * moveSpeed;

            if (jumpPressed)
            {
                moveDirection.y = jumpPower;
            }
        }
        else
        {
            moveDirection = new Vector3(LeftRightInput * moveSpeed, moveDirection.y, BackwardForwardInput * moveSpeed);
            moveDirection = transform.TransformDirection(moveDirection);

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
    }

    void processRotation()
    {
        float horizontalLookInput = inputManager.horizontalLookAxis;
        Vector3 playerRotation = transform.rotation.eulerAngles;
        transform.rotation = Quaternion.Euler(new Vector3(playerRotation.x,
        playerRotation.y + horizontalLookInput * lookSpeed * GameSettings.Sensitivity * Time.deltaTime, playerRotation.z));
    }
}

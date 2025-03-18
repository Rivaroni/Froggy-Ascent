using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class PlayerInputController : MonoBehaviour
{
    [Header("UI Controls")]
    public Button leftButton;
    public Button rightButton;
    public Button jumpButton;

    [Header("Mode Toggle")]
    public Button modeToggleButton;

    [Header("Debug Settings")]
    public bool debugControls = false;

    private bool isLeftPressed = false;
    private bool isRightPressed = false;
    private bool isJumpPressed = false;
    private bool wasJumpPressed = false;

    private PlayerMovementController movementController;
    private PlayerJumpController jumpController;
    private PlayerModeController modeController;
    private PlayerGrappleController grappleController;

    private void Awake()
    {
        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
        modeController = GetComponent<PlayerModeController>();
        grappleController = GetComponent<PlayerGrappleController>();
    }

    private void Start()
    {
        SetupButtonListeners();
    }

    void Update()
    {
        if (debugControls)
        {
            HandleKeyboardInput();
        }
        else
        {
            HandleButtonInput();
        }

        if (jumpController.IsChargingJump() || 
            (grappleController != null && grappleController.IsCharging()))
        {
            movementController.Stop();
        }
    }

    private void HandleKeyboardInput()
    {
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        movementController.SetHorizontalInput(horizontalInput);
        movementController.Move();

        if (Input.GetKeyDown(KeyCode.G))
        {
            modeController.ToggleMode();
        }

        // Process input based on current mode
        if (modeController.GetCurrentMode() == PlayerModeController.PlayerMode.Jump)
        {
            bool jumpButtonDown = Input.GetButtonDown("Jump");
            bool jumpButtonHeld = Input.GetButton("Jump");
            bool jumpButtonUp = Input.GetButtonUp("Jump");

            jumpController.ProcessJumpInput(jumpButtonDown, jumpButtonHeld, jumpButtonUp, horizontalInput);
        }
        else // Grapple mode
        {
            bool grappleButtonDown = Input.GetButtonDown("Jump");
            bool grappleButtonHeld = Input.GetButton("Jump");
            bool grappleButtonUp = Input.GetButtonUp("Jump");

            switch (grappleController.GetCurrentState())
            {
                case PlayerGrappleController.GrappleState.Idle:
                    if (grappleButtonDown)
                        grappleController.StartCharging();
                    break;
                case PlayerGrappleController.GrappleState.Charging:
                    if (grappleButtonHeld)
                        grappleController.ChargeGrapple(horizontalInput);
                    if (grappleButtonUp)
                        grappleController.ShootGrapple();
                    break;
                case PlayerGrappleController.GrappleState.Connected:
                    if (grappleButtonDown)
                        grappleController.PullTowardsGrapple();
                    break;
                case PlayerGrappleController.GrappleState.Pulling:
                    if (grappleButtonDown)
                        grappleController.ReleaseGrapple();
                    break;
            }
        }
    }

   private void HandleButtonInput()
{
    float horizontalInput = 0f;
    if (isLeftPressed) horizontalInput -= 1f;
    if (isRightPressed) horizontalInput += 1f;

    movementController.SetHorizontalInput(horizontalInput);
    
    // Only move if not charging jump or grapple
    bool isCharging = jumpController.IsChargingJump() || 
                    (grappleController != null && grappleController.IsCharging());
    if (!isCharging)
    {
        movementController.Move();
    }

    bool jumpButtonDown = isJumpPressed && !wasJumpPressed;
    bool jumpButtonHeld = isJumpPressed;
    bool jumpButtonUp = !isJumpPressed && wasJumpPressed;

    // Get the current player state
    bool isGrounded = jumpController.IsGrounded();
    bool isGrappling = (grappleController != null && 
                      (grappleController.GetCurrentState() == PlayerGrappleController.GrappleState.Connected ||
                       grappleController.GetCurrentState() == PlayerGrappleController.GrappleState.Pulling));

    // Process input based on current mode
    if (modeController.GetCurrentMode() == PlayerModeController.PlayerMode.Jump)
    {
        // Only start jump charge when grounded
        if (jumpButtonDown && isGrounded && !jumpController.IsChargingJump())
        {
            jumpController.StartJumpCharge(horizontalInput);
            movementController.Stop();
        }
        else if (isGrounded)
        {
            // Process jump input when grounded
            jumpController.ProcessJumpInput(jumpButtonDown, jumpButtonHeld, jumpButtonUp, horizontalInput);
        }
        // Ignore jump inputs when in the air
    }
    else // Grapple mode
    {
        PlayerGrappleController.GrappleState grappleState = grappleController.GetCurrentState();
        
        switch (grappleState)
        {
            case PlayerGrappleController.GrappleState.Idle:
                // Only allow starting grapple charge when grounded
                if (jumpButtonDown && isGrounded)
                {
                    grappleController.StartCharging();
                    movementController.Stop();
                }
                break;
                
            case PlayerGrappleController.GrappleState.Charging:
                if (jumpButtonHeld)
                    grappleController.ChargeGrapple(horizontalInput);
                if (jumpButtonUp)
                    grappleController.ShootGrapple();
                break;
                
            case PlayerGrappleController.GrappleState.Connected:
                // Allow grapple actions when connected
                if (jumpButtonDown)
                    grappleController.PullTowardsGrapple();
                break;
                
            case PlayerGrappleController.GrappleState.Pulling:
                // Allow release when actively pulling
                if (jumpButtonDown)
                    grappleController.ReleaseGrapple();
                break;
                
            // Prevent any jump actions in other grapple states
            default:
                break;
        }
    }

    wasJumpPressed = isJumpPressed;
}
    private void SetupButtonListeners()
    {
        SetupButtonEvents(leftButton,
            () => isLeftPressed = true,
            () => isLeftPressed = false);

        SetupButtonEvents(rightButton,
            () => isRightPressed = true,
            () => isRightPressed = false);

        SetupButtonEvents(jumpButton,
            () => isJumpPressed = true,
            () => isJumpPressed = false);

        SetupButtonEvents(modeToggleButton,
            () => modeController.ToggleMode(),
            () => { });
    }

    private void SetupButtonEvents(Button button, System.Action onPointerDown, System.Action onPointerUp)
    {
        if (button == null) return;

        EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = button.gameObject.AddComponent<EventTrigger>();

        if (trigger.triggers == null)
            trigger.triggers = new List<EventTrigger.Entry>();

        var pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        pointerDown.callback.AddListener((data) => { onPointerDown?.Invoke(); });
        trigger.triggers.Add(pointerDown);

        var pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        pointerUp.callback.AddListener((data) => { onPointerUp?.Invoke(); });
        trigger.triggers.Add(pointerUp);
    }
}
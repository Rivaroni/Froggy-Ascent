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
    
    [Header("Input Cooldowns")]
    public float modeToggleCooldown = 0.5f;
    private float modeToggleTimer = 0f;
    
    public float grappleModeJumpCooldown = 0.3f; // Cooldown only for jump button when in grapple mode
    private float grappleModeJumpTimer = 0f;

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
    private PlayerCollisionController collisionController;

    private void Awake()
    {
        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
        modeController = GetComponent<PlayerModeController>();
        grappleController = GetComponent<PlayerGrappleController>();
        collisionController = GetComponent<PlayerCollisionController>();
    }

    private void Start()
    {
        SetupButtonListeners();
    }

    void Update()
    {
        // Update cooldown timers
        if (modeToggleTimer > 0)
        {
            modeToggleTimer -= Time.deltaTime;
        }
        
        if (grappleModeJumpTimer > 0)
        {
            grappleModeJumpTimer -= Time.deltaTime;
        }
        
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

        if (Input.GetKeyDown(KeyCode.G) && modeToggleTimer <= 0)
        {
            TryToggleMode();
        }

        // Process input based on current mode
        if (modeController.GetCurrentMode() == PlayerModeController.PlayerMode.Jump)
        {
            // Regular jump mode - no cooldown
            bool jumpButtonDown = Input.GetButtonDown("Jump");
            bool jumpButtonHeld = Input.GetButton("Jump");
            bool jumpButtonUp = Input.GetButtonUp("Jump");

            jumpController.ProcessJumpInput(jumpButtonDown, jumpButtonHeld, jumpButtonUp, horizontalInput);
        }
        else // Grapple mode - use cooldown for jump button
        {
            bool grappleButtonDown = Input.GetButtonDown("Jump") && grappleModeJumpTimer <= 0;
            bool grappleButtonHeld = Input.GetButton("Jump");
            bool grappleButtonUp = Input.GetButtonUp("Jump");

            // Apply cooldown when pressing jump in grapple mode
            if (grappleButtonDown)
            {
                grappleModeJumpTimer = grappleModeJumpCooldown;
            }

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
        movementController.Move();

        // Process input based on current mode
        if (modeController.GetCurrentMode() == PlayerModeController.PlayerMode.Jump)
        {
            // Regular jump mode - no cooldown
            bool jumpButtonDown = isJumpPressed && !wasJumpPressed;
            bool jumpButtonHeld = isJumpPressed;
            bool jumpButtonUp = !isJumpPressed && wasJumpPressed;

            if (jumpButtonDown && jumpController.IsGrounded() && !jumpController.IsChargingJump())
            {
                jumpController.StartJumpCharge(horizontalInput);
                movementController.Stop();
                wasJumpPressed = isJumpPressed;
                return;
            }

            jumpController.ProcessJumpInput(jumpButtonDown, jumpButtonHeld, jumpButtonUp, horizontalInput);
        }
        else // Grapple mode - use cooldown for jump button
        {
            bool jumpButtonDown = isJumpPressed && !wasJumpPressed && grappleModeJumpTimer <= 0;
            bool jumpButtonHeld = isJumpPressed;
            bool jumpButtonUp = !isJumpPressed && wasJumpPressed;

            // Apply cooldown when pressing jump in grapple mode
            if (jumpButtonDown)
            {
                grappleModeJumpTimer = grappleModeJumpCooldown;
            }

            switch (grappleController.GetCurrentState())
            {
                case PlayerGrappleController.GrappleState.Idle:
                    if (jumpButtonDown)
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
                    if (jumpButtonDown)
                        grappleController.PullTowardsGrapple();
                    break;
                case PlayerGrappleController.GrappleState.Pulling:
                    if (jumpButtonDown)
                        grappleController.ReleaseGrapple();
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

        // Use the method with cooldown for mode toggle
        SetupButtonEvents(modeToggleButton,
            () => { if (modeToggleTimer <= 0) TryToggleMode(); },
            () => { });
    }
    
    private void TryToggleMode()
    {
        if (modeToggleTimer <= 0)
        {
            bool success = modeController.ToggleMode();
            if (success)
            {
                modeToggleTimer = modeToggleCooldown;
            }
        }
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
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
    
    [Header("Debug Settings")]
    public bool debugControls = false;
    
    private bool isLeftPressed = false;
    private bool isRightPressed = false;
    private bool isJumpPressed = false;
    private bool wasJumpPressed = false;
    
    private PlayerMovementController movementController;
    private PlayerJumpController jumpController;
    
    private void Awake()
    {
        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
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
        
        if (jumpController.IsChargingJump())
        {
            movementController.Stop();
        }
    }
    
    private void HandleKeyboardInput()
    {
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        movementController.SetHorizontalInput(horizontalInput);
        movementController.Move();
        
        bool jumpButtonDown = Input.GetButtonDown("Jump");
        bool jumpButtonHeld = Input.GetButton("Jump");
        bool jumpButtonUp = Input.GetButtonUp("Jump");
        
        jumpController.ProcessJumpInput(jumpButtonDown, jumpButtonHeld, jumpButtonUp, horizontalInput);
    }
    
    private void HandleButtonInput()
    {
        float horizontalInput = 0f;
        if (isLeftPressed) horizontalInput -= 1f;
        if (isRightPressed) horizontalInput += 1f;
        
        movementController.SetHorizontalInput(horizontalInput);
        movementController.Move();
        
        bool jumpButtonDown = isJumpPressed && !wasJumpPressed;
        if (jumpButtonDown)
        {
            if (jumpController.IsGrounded() && !jumpController.IsChargingJump())
            {
                jumpController.StartJumpCharge(horizontalInput);
                movementController.Stop();
                return;
            }
        }
        bool jumpButtonHeld = isJumpPressed;
        bool jumpButtonUp = !isJumpPressed && wasJumpPressed;
        
        jumpController.ProcessJumpInput(jumpButtonDown, jumpButtonHeld, jumpButtonUp, horizontalInput);
        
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
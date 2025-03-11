using UnityEngine;

public class PlayerJumpController : MonoBehaviour
{
    [Header("Jump Settings")]
    public float maxJumpForce = 20f;
    public float minJumpForce = 5f;
    public float jumpChargeRate = 15f;
    public float verticalJumpMultiplier = 0.8f;
    public float horizontalJumpMultiplier = 1f;
    public float baseHorizontalVelocity = 10f;
    public float minBounce = 0.1f;
    public float maxBounce = 1.0f;

    [Header("Input Buffer Settings")]
    public float inputBufferDuration = 0.2f;

    // Jump state tracking
    private bool isChargingJump = false;
    private float jumpForce = 0f;
    private float storedHorizontalInput = 0f;
    private float bufferedHorizontalInput = 0f;
    private float inputBufferTimer = 0f;
    private int direction = 1;
    private bool isGrounded = false;
    private bool isJumping = false;
    private bool jumpPending = false;
    private Vector2 pendingJumpVelocity = Vector2.zero;

    // Component references
    private PlayerMovementController movementController;
    private Animator animator;
    private PlayerCollisionController collisionController;
    private PlayerJumpUIController jumpUIController;
    private Rigidbody2D rb;
    
    // Animation parameter names from original PlayerController
    private static readonly string ANIM_GROUNDED = "Grounded";
    private static readonly string ANIM_HIT = "Hit";
    private static readonly string ANIM_JUMP = "Jump";
    private static readonly string ANIM_JUMP_START = "JumpStart";
    private static readonly string ANIM_IS_WALKING = "IsWalking";

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movementController = GetComponent<PlayerMovementController>();
        animator = GetComponent<Animator>();
        collisionController = GetComponent<PlayerCollisionController>();
        jumpUIController = GetComponent<PlayerJumpUIController>();
    }

    private void Update()
    {
        if (inputBufferTimer > 0f)
        {
            inputBufferTimer -= Time.deltaTime;
            
            if (inputBufferTimer <= 0f && isChargingJump)
            {
                storedHorizontalInput = 0f;
                jumpUIController.UpdateJumpArrows(isChargingJump, storedHorizontalInput, jumpForce);
            }
        }
    }

    public void TryApplyPendingJump()
    {
        if (jumpPending)
        {
            rb.velocity = pendingJumpVelocity;
            jumpPending = false;
        }
    }

    public float GetCurrentJumpForce()
    {
        return jumpForce;
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public void ProcessJumpInput(bool jumpButtonDown, bool jumpButtonHeld, bool jumpButtonUp, float horizontalInput)
    {
        // Using approach from original PlayerController
        if (!isGrounded || collisionController.IsOnSlope())
        {
            if (isChargingJump)
            {
                CancelJumpCharge();
            }
            return;
        }

        // Jump button initially pressed - based on original code
        if (jumpButtonDown && isGrounded)
        {
            StartJumpCharge(horizontalInput);
        }

        // Jump button held down - similar to original HandleJump method
        if (jumpButtonHeld && isGrounded && isChargingJump)
        {
            ChargeJump(horizontalInput);
            
            // Auto-execute if max force reached (from original)
            if (jumpForce >= maxJumpForce)
            {
                ExecuteJump();
            }
        }

        // Jump button released
        if (jumpButtonUp && isChargingJump)
        {
            ExecuteJump();
        }
    }

    private void StartJumpCharge(float horizontalInput)
    {
        // Using original PlayerController approach
        isChargingJump = true;
        jumpForce = minJumpForce;

        // Set animation state directly like in original
        animator.SetTrigger(ANIM_JUMP_START);
        animator.SetBool(ANIM_IS_WALKING, false);
        animator.SetBool(ANIM_HIT, false);

        // Store input direction
        storedHorizontalInput = horizontalInput;

        if (!Mathf.Approximately(horizontalInput, 0f))
        {
            bufferedHorizontalInput = horizontalInput;
            inputBufferTimer = inputBufferDuration;

            float effectiveDirection = Mathf.Sign(storedHorizontalInput);
            if (effectiveDirection * direction < 0)
            {
                FlipDirection();
            }
        }
        else
        {
            bufferedHorizontalInput = 0f;
            inputBufferTimer = 0f;
        }

        // Update UI
        jumpUIController.UpdateJumpArrows(isChargingJump, storedHorizontalInput, jumpForce);
        
        // Update physics
        movementController.SetChargingJump(true);
        collisionController.ApplyBounceMaterial(minBounce);

        if (!collisionController.IsOnIce())
        {
            movementController.Stop();
        }
    }

    private void ChargeJump(float horizontalInput)
    {
        // Increment jump force like in original
        jumpForce += jumpChargeRate * Time.deltaTime;
        jumpForce = Mathf.Clamp(jumpForce, minJumpForce, maxJumpForce);

        // Handle input buffering - same approach as original
        if (!Mathf.Approximately(horizontalInput, 0f))
        {
            bufferedHorizontalInput = horizontalInput;
            inputBufferTimer = inputBufferDuration;
            storedHorizontalInput = horizontalInput;

            if (horizontalInput * direction < 0)
            {
                FlipDirection();
            }
        }
        else if (inputBufferTimer > 0f)
        {
            storedHorizontalInput = bufferedHorizontalInput;
        }
        else
        {
            storedHorizontalInput = 0f;
        }

        // Stop horizontal movement during charge on non-ice surfaces
        if (!collisionController.IsOnIce())
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        // Update bounce material based on charge - like original
        if (collisionController != null)
        {
            float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
            float bounciness = Mathf.Lerp(minBounce, maxBounce, r);
            collisionController.SetBounciness(bounciness);
        }

        // Update UI
        jumpUIController.UpdateJumpArrows(isChargingJump, storedHorizontalInput, jumpForce);
    }

    private void ExecuteJump()
    {
        if (!isChargingJump) return;

        isJumping = true;
        
        // Trigger jump animation directly like in original
        animator.SetTrigger(ANIM_JUMP);

        // Calculate jump velocity based on charge - kept the same ratio math
        float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
        float verticalVelocity = Mathf.Lerp(minJumpForce * verticalJumpMultiplier, 
                                         maxJumpForce * verticalJumpMultiplier, 
                                         r);

        // Calculate horizontal velocity - using original approach
        float horizontalVelocity;
        if (r < 0.5f)
        {
            horizontalVelocity = storedHorizontalInput * Mathf.Lerp(0, 
                                                           baseHorizontalVelocity * horizontalJumpMultiplier, 
                                                           r / 0.5f);
        }
        else
        {
            horizontalVelocity = storedHorizontalInput * baseHorizontalVelocity * horizontalJumpMultiplier;
        }

        // Store jump velocity for later application - same as original
        pendingJumpVelocity = new Vector2(horizontalVelocity, verticalVelocity);
        jumpPending = true;

        // Reset jump charge state
        jumpForce = 0f;
        isChargingJump = false;
        
        // Update UI and components
        jumpUIController.HideJumpArrows();
        movementController.SetChargingJump(false);
    }

    public void CancelJumpCharge()
    {
        if (!isChargingJump) return;

        isChargingJump = false;
        jumpForce = 0f;

        // Update UI
        jumpUIController.HideJumpArrows();

        // Send cancel trigger like original
        animator.SetTrigger("CancelJumpCharge");
        animator.ResetTrigger(ANIM_JUMP_START);
        
        // Update components
        movementController.SetChargingJump(false);
    }

    public void SetGroundedState(bool grounded)
    {
        bool wasGrounded = isGrounded;
        isGrounded = grounded;

        // Using original logic for landing
        if (isGrounded && !wasGrounded)
        {
            if (!collisionController.IsOnIce())
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);
            }
            
            isJumping = false;
            
            if (isChargingJump)
            {
                CancelJumpCharge();
            }
            
            // Reset materials and animation states
            collisionController.SwitchToNormalMaterial();
            animator.SetBool(ANIM_HIT, false);
            
            if (collisionController != null)
            {
                collisionController.SetBounciness(minBounce);
            }

            // Clear input buffer - same as original
            storedHorizontalInput = 0f;
            bufferedHorizontalInput = 0f;
            inputBufferTimer = 0f;
        }
    }

    // State queries
    public bool IsChargingJump() { return isChargingJump; }
    public bool IsJumping() { return isJumping; }
    public bool IsJumpPending() { return jumpPending; }
    public Vector2 GetPendingJumpVelocity() { return pendingJumpVelocity; }
    public float GetStoredHorizontalInput() { return storedHorizontalInput; }
    public int GetDirection() { return direction; }
    
    public void SetDirection(int newDirection) { direction = newDirection; }

    private void FlipDirection()
    {
        transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
        direction *= -1;
    }
}
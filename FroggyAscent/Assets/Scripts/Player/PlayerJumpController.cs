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
    private bool isVerticalJump = false;

    private PlayerMovementController movementController;
    private PlayerAnimationController animationController;
    private PlayerCollisionController collisionController;
    private PlayerJumpUIController jumpUIController;
    private PlayerIcePhysicsController icePhysicsController;
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movementController = GetComponent<PlayerMovementController>();
        animationController = GetComponent<PlayerAnimationController>();
        collisionController = GetComponent<PlayerCollisionController>();
        jumpUIController = GetComponent<PlayerJumpUIController>();
        icePhysicsController = GetComponent<PlayerIcePhysicsController>();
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

            icePhysicsController.CompletelyDisableIcePhysics();
            
            collisionController.SetOnIce(false);
            
            if (isVerticalJump && collisionController.IsCollidingWithWall())
            {
                collisionController.SwitchToNormalMaterial();
            }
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
    
    public bool IsVerticalJump()
    {
        return isVerticalJump;
    }

    public void ProcessJumpInput(bool jumpButtonDown, bool jumpButtonHeld, bool jumpButtonUp, float horizontalInput)
    {
        if (!isGrounded || collisionController.IsOnSlope())
        {
            if (isChargingJump)
            {
                CancelJumpCharge();
            }
            return;
        }

        // Jump button initially pressed
        if (jumpButtonDown && isGrounded)
        {
            StartJumpCharge(horizontalInput);
        }

        // Jump button held down
        if (jumpButtonHeld && isGrounded && isChargingJump)
        {
            ChargeJump(horizontalInput);
            
            // Auto-execute if max force reached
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

    public void StartJumpCharge(float horizontalInput)
    {
        isChargingJump = true;
        jumpForce = minJumpForce;
        rb.velocity = new Vector2(0f, rb.velocity.y);
        movementController.SetChargingJump(true);

        animationController.TriggerJumpStart();
        animationController.SetWalking(false);
        animationController.SetHit(false);

        storedHorizontalInput = horizontalInput;
        isVerticalJump = Mathf.Approximately(horizontalInput, 0f);

        if (!isVerticalJump)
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

        jumpUIController.UpdateJumpArrows(isChargingJump, storedHorizontalInput, jumpForce);
        
        movementController.SetChargingJump(true);
        
        if (!(isVerticalJump && collisionController.IsCollidingWithWall()))
        {
            collisionController.ApplyBounceMaterial(minBounce);
        }
        else
        {
            collisionController.SwitchToNormalMaterial();
        }

        bool isOnIce = icePhysicsController.IsOnIce();
        if (!isOnIce)
        {
            movementController.Stop();
        }
    }

    private void ChargeJump(float horizontalInput)
    {
        jumpForce += jumpChargeRate * Time.deltaTime;
        jumpForce = Mathf.Clamp(jumpForce, minJumpForce, maxJumpForce);

        if (!Mathf.Approximately(horizontalInput, 0f))
        {
            bufferedHorizontalInput = horizontalInput;
            inputBufferTimer = inputBufferDuration;
            storedHorizontalInput = horizontalInput;
            isVerticalJump = false;
            collisionController.isVerticalJump = false;

            if (horizontalInput * direction < 0)
            {
                FlipDirection();
            }
        }
        else if (inputBufferTimer > 0f)
        {
            storedHorizontalInput = bufferedHorizontalInput;
            isVerticalJump = Mathf.Approximately(storedHorizontalInput, 0f);
        }
        else
        {
            storedHorizontalInput = 0f;
            isVerticalJump = true;
            collisionController.isVerticalJump = true;
        }

        bool isOnIce = icePhysicsController.IsOnIce();
        if (!isOnIce)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        if (collisionController != null)
        {
            float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
            float bounciness = Mathf.Lerp(minBounce, maxBounce, r);
            
            if (!(isVerticalJump && collisionController.IsCollidingWithWall()))
            {
                collisionController.SetBounciness(bounciness);
                collisionController.SwitchToBounceMaterial();
            }
            else
            {
                collisionController.SwitchToNormalMaterial();
            }
        }

        jumpUIController.UpdateJumpArrows(isChargingJump, storedHorizontalInput, jumpForce);
    }

    private void ExecuteJump()
    {
        if (!isChargingJump) return;

        isJumping = true;
        
        animationController.TriggerJump();

        float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
        float verticalVelocity = Mathf.Lerp(minJumpForce * verticalJumpMultiplier, 
                                         maxJumpForce * verticalJumpMultiplier, 
                                         r);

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

        bool isOnIce = icePhysicsController.IsOnIce();
        if (isOnIce && Mathf.Approximately(storedHorizontalInput, 0f))
        {
            Vector2 iceVelocity = icePhysicsController.GetIceVelocity();
            if (Mathf.Abs(iceVelocity.x) > 1f)
            {
                float preservedVelocity = iceVelocity.x * 0.7f;
                horizontalVelocity = preservedVelocity;
                isVerticalJump = false;
            }
        }

        pendingJumpVelocity = new Vector2(horizontalVelocity, verticalVelocity);
        jumpPending = true;
    bool isActuallyVertical = Mathf.Approximately(storedHorizontalInput, 0f);
    
    if (isActuallyVertical)
    {
        horizontalVelocity = 0f;
        isVerticalJump = true;
        collisionController.isVerticalJump = true;
    }
    else
    {
        isVerticalJump = false;
    }
        // If this is a vertical jump against a wall, force normal material
        if (isVerticalJump && collisionController.IsCollidingWithWall())
        {
            collisionController.SwitchToNormalMaterial();
        }

        jumpForce = 0f;
        isChargingJump = false;
        
        jumpUIController.HideJumpArrows();
        movementController.SetChargingJump(false);
    }

    public void CancelJumpCharge()
    {
        if (!isChargingJump) return;

        isChargingJump = false;
        jumpForce = 0f;
        isVerticalJump = false;

        jumpUIController.HideJumpArrows();

        animationController.TriggerCancelJumpCharge();
        animationController.ResetJumpStartTrigger();
        
        movementController.SetChargingJump(false);
    }

    public void SetGroundedState(bool grounded)
    {
        bool wasGrounded = isGrounded;
        isGrounded = grounded;

        if (isGrounded && !wasGrounded)
        {
            if (!collisionController.IsOnIce())
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);
            }
            
            isJumping = false;
            isVerticalJump = false;
            
            if (isChargingJump)
            {
                CancelJumpCharge();
            }
            
            collisionController.SwitchToNormalMaterial();
            animationController.SetHit(false);
            
            if (collisionController != null)
            {
                collisionController.SetBounciness(minBounce);
            }

            storedHorizontalInput = 0f;
            bufferedHorizontalInput = 0f;
            inputBufferTimer = 0f;
        }
    }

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
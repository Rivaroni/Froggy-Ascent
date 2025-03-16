using UnityEngine;

public class PlayerIcePhysicsController : MonoBehaviour
{
    [Header("Ice Physics Settings")]
    public float iceAcceleration = 2f;
    public float iceDeceleration = 0.2f;
    public float minIceDeceleration = 0.5f;
    public float maxIceDeceleration = 5f;
    public float maxIceSpeed = 12f;  // This will now be a true max speed cap
    public float iceTurnControl = 0.3f;
    public float chargingDeceleration = 0.45f;
    
    [Header("Direction Change Settings")]
    [Range(0f, 1f)]
    public float directionChangeDamping = 0.5f;  // How much to slow down when changing directions
    public float directionChangeCooldown = 0.3f;  // How long to apply damping after direction change
    
    // New setting to control initial momentum retention
    [Range(0f, 1f)]
    public float initialMomentumRetention = 0.7f;

    private bool isOnIce = false;
    private bool wasOnIce = false;
    private bool justLandedOnIce = false;
    private Vector2 iceVelocity = Vector2.zero;
    
    // Track previous input for detecting direction changes
    private float prevInputDirection = 0f;
    private float directionChangeTime = 0f;

    private Rigidbody2D rb;
    private PlayerMovementController movementController;
    private PlayerJumpController jumpController;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
    }

    private void FixedUpdate()
    {
        if (isOnIce)
        {
            HandleIcePhysics();
        }
        else if (wasOnIce)
        {
            rb.velocity = iceVelocity;
            iceVelocity = Vector2.zero;
        }

        wasOnIce = isOnIce;
    }

    public void SetOnIce(bool onIce, bool justLanded = true)
    {
        if (onIce && !isOnIce)
        {
            // Store current velocity but cap it to prevent unexpected boosts
            iceVelocity = rb.velocity;
            
            // Cap the initial velocity to maxIceSpeed instead of increasing the max speed
            if (Mathf.Abs(iceVelocity.x) > maxIceSpeed)
            {
                iceVelocity.x = Mathf.Sign(iceVelocity.x) * maxIceSpeed * initialMomentumRetention;
            }
            
            // Make sure we have no direction change history when first landing on ice
            prevInputDirection = 0f;
            directionChangeTime = 0f;
            
            justLandedOnIce = justLanded;
        }

        isOnIce = onIce;

        if (!onIce)
        {
            justLandedOnIce = false;
        }
    }

    public bool IsOnIce()
    {
        return isOnIce;
    }

    public void ResetIceVelocity()
    {
        iceVelocity = Vector2.zero;
        justLandedOnIce = false;
        prevInputDirection = 0f;
        directionChangeTime = 0f;
    }

    private void HandleIcePhysics()
    {
        float moveInput = movementController.GetHorizontalInput();
        float currentInputDirection = Mathf.Sign(moveInput);
        
        // First-frame handling: if this is the very first frame on ice
        bool isFirstFrame = !wasOnIce;
        if (isFirstFrame)
        {
            // Initialize ice velocity when first touching ice
            iceVelocity = rb.velocity;
            
            // Cap initial velocity here to be safe
            if (Mathf.Abs(iceVelocity.x) > maxIceSpeed)
            {
                iceVelocity.x = Mathf.Sign(iceVelocity.x) * maxIceSpeed * initialMomentumRetention;
            }
            
            // Important: handle landing with directional input already pressed
            // But DON'T apply this logic if we're charging a jump
            if (Mathf.Abs(moveInput) > 0.1f && !jumpController.IsChargingJump())
            {
                // If landing on ice while already pressing a direction,
                // don't allow immediate acceleration
                prevInputDirection = currentInputDirection;
                directionChangeTime = directionChangeCooldown * 0.5f;
            }
            
            // We no longer return early on the first frame to ensure all physics are applied
            // even when pressing jump immediately on ice
        }
        
        // Check for direction change
        if (currentInputDirection != 0 && prevInputDirection != 0 && 
            currentInputDirection != prevInputDirection && Mathf.Abs(moveInput) > 0.1f)
        {
            // When changing direction, damp the velocity and start cooldown
            iceVelocity.x *= directionChangeDamping;
            directionChangeTime = directionChangeCooldown;
        }
        
        // Decrement direction change timer
        if (directionChangeTime > 0)
        {
            directionChangeTime -= Time.fixedDeltaTime;
        }
        
        // Save current input direction for next frame
        if (Mathf.Abs(moveInput) > 0.1f)
        {
            prevInputDirection = currentInputDirection;
        }

        if (jumpController.IsChargingJump())
        {
            iceVelocity.x = Mathf.MoveTowards(iceVelocity.x, 0, chargingDeceleration * Time.fixedDeltaTime);
        }
        else if (Mathf.Abs(moveInput) > 0.1f)
        {
            if (justLandedOnIce && Mathf.Abs(iceVelocity.x) > 0.2f)
            {
                iceVelocity.x = Mathf.MoveTowards(iceVelocity.x, 0, maxIceDeceleration * Time.fixedDeltaTime);
            }
            else
            {
                justLandedOnIce = false;

                float currentSpeedRatio = Mathf.Abs(iceVelocity.x) / maxIceSpeed;
                float dynamicAcceleration = iceAcceleration * (1f - Mathf.Clamp01(currentSpeedRatio * 0.5f));
                
                // Apply reduced acceleration during direction change cooldown
                float acceleration = moveInput * dynamicAcceleration * Time.fixedDeltaTime;
                if (directionChangeTime > 0)
                {
                    // Reduce acceleration after direction change to prevent boost
                    acceleration *= 0.5f;
                }

                if (Mathf.Sign(moveInput) != Mathf.Sign(iceVelocity.x))
                {
                    // Apply consistent turn control regardless of speed
                    acceleration *= iceTurnControl;
                }

                iceVelocity.x += acceleration;
            }
        }
        else
        {
            if (justLandedOnIce)
            {
                iceVelocity.x = Mathf.MoveTowards(iceVelocity.x, 0, maxIceDeceleration * Time.fixedDeltaTime);
                if (Mathf.Abs(iceVelocity.x) < 0.01f)
                {
                    iceVelocity.x = 0;
                    justLandedOnIce = false;
                }
            }
            else
            {
                float walkingDeceleration = 0.15f;
                iceVelocity.x = Mathf.MoveTowards(iceVelocity.x, 0, walkingDeceleration * Time.fixedDeltaTime);
            }
        }

        // Always clamp to maintain proper speed limits
        iceVelocity.x = Mathf.Clamp(iceVelocity.x, -maxIceSpeed, maxIceSpeed);
        iceVelocity.y = rb.velocity.y;

        rb.velocity = iceVelocity;
    }

    public Vector2 GetIceVelocity()
    {
        return iceVelocity;
    }

    public void CompletelyDisableIcePhysics()
    {
        isOnIce = false;
        wasOnIce = false;
        justLandedOnIce = false;
        iceVelocity = Vector2.zero;
        prevInputDirection = 0f;
        directionChangeTime = 0f;
    }
}
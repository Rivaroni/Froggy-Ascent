using UnityEngine;

[ExecuteAlways]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public Transform canvasTransform;
    
    // Component references
    private PlayerMovementController movementController;
    private PlayerJumpController jumpController;
    private PlayerCollisionController collisionController;
    private PlayerIcePhysicsController icePhysicsController;
    private PlayerInputController inputController;
    private PlayerJumpUIController jumpUIController;
    private PlayerJumpArcVisualizer jumpArcVisualizer;
    
    private Rigidbody2D rb;
    private Animator animator;
    private bool isGrappling = false;
    
    // Animation parameter names from original PlayerController
    private static readonly string ANIM_GROUNDED = "Grounded";
    private static readonly string ANIM_HIT = "Hit";
    private static readonly string ANIM_JUMP = "Jump";
    private static readonly string ANIM_JUMP_START = "JumpStart";
    private static readonly string ANIM_IS_WALKING = "IsWalking";
    
    private void Awake()
    {
        // Get all required components
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        
        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
        collisionController = GetComponent<PlayerCollisionController>();
        icePhysicsController = GetComponent<PlayerIcePhysicsController>();
        inputController = GetComponent<PlayerInputController>();
        jumpUIController = GetComponent<PlayerJumpUIController>();
        jumpArcVisualizer = GetComponent<PlayerJumpArcVisualizer>();
    }
    
    private void Start()
    {
        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }
    
    private void Update()
    {
        if (!Application.isPlaying)
            return;

        if (isGrappling)
            return;
            
        collisionController.CheckGrounded();
        FlipSprite();
    }
    
    private void FixedUpdate()
    {
        if (isGrappling)
            return;
        
        if (jumpController.IsJumpPending())
        {
            jumpController.TryApplyPendingJump();
            icePhysicsController.SetOnIce(false);
            icePhysicsController.ResetIceVelocity();
        }
        else if (icePhysicsController.IsOnIce())
        {
            // Ice physics are handled by the ice physics controller
        }
        else
        {
            // Original PlayerController.cs logic
            // Apply fall speed limits
            if (rb.velocity.y < movementController.maxFallSpeed)
            {
                rb.velocity = new Vector2(rb.velocity.x, movementController.maxFallSpeed);
            }
            
            // Handle bounce material based on ground detection
            if (!collisionController.CheckGroundBelow())
                collisionController.SwitchToBounceMaterial();
            else
                collisionController.SwitchToNormalMaterial();
                
            // Limit horizontal velocity like in original
            rb.velocity = new Vector2(
                Mathf.Clamp(rb.velocity.x, -movementController.maxBounceHorizontalVelocity, movementController.maxBounceHorizontalVelocity), 
                rb.velocity.y);
        }
    }
    
    private void FlipSprite()
    {
        if (!collisionController.IsGrounded())
            return;
                
        float effectiveInput = jumpController.IsChargingJump() ? 
            jumpController.GetStoredHorizontalInput() : 
            movementController.GetHorizontalInput();
                
        int direction = jumpController.GetDirection();
            
        if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * direction < 0)
        {
            transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
            jumpController.SetDirection(-direction);
        }
            
        if (canvasTransform != null)
        {
            canvasTransform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
        }
        
        jumpUIController.UpdateJumpArrows(jumpController.IsChargingJump(), 
                                        jumpController.GetStoredHorizontalInput(), 
                                        jumpController.GetCurrentJumpForce());
    }
        
    public void SetGrappling(bool grappling)
    {
        isGrappling = grappling;
        
        if (grappling)
        {
            if (jumpController.IsChargingJump())
            {
                jumpController.CancelJumpCharge();
            }
        }
    }
}
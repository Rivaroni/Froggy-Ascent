using UnityEngine;

[ExecuteAlways]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public Transform canvasTransform;
    
    private PlayerMovementController movementController;
    private PlayerJumpController jumpController;
    private PlayerCollisionController collisionController;
    private PlayerAnimationController animationController;
    private PlayerIcePhysicsController icePhysicsController;
    private PlayerInputController inputController;
    private PlayerJumpUIController jumpUIController;
    private PlayerJumpArcVisualizer jumpArcVisualizer;
    
    private Rigidbody2D rb;
    private bool isGrappling = false;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        
        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
        collisionController = GetComponent<PlayerCollisionController>();
        animationController = GetComponent<PlayerAnimationController>();
        icePhysicsController = GetComponent<PlayerIcePhysicsController>();
        inputController = GetComponent<PlayerInputController>();
        jumpUIController = GetComponent<PlayerJumpUIController>();
        jumpArcVisualizer = GetComponent<PlayerJumpArcVisualizer>();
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
        
        // Apply any pending jump - do this first to ensure consistent physics
        if (jumpController.IsJumpPending())
        {
            // Use the dedicated method to apply jump in a physics-consistent way
            jumpController.TryApplyPendingJump();
            
            // Additional reset for ice physics
            icePhysicsController.SetOnIce(false);
            icePhysicsController.ResetIceVelocity();
        }
        else if (icePhysicsController.IsOnIce())
        {
            // Handle ice physics if not jumping
            // Already managed in icePhysicsController.FixedUpdate()
        }
        else
        {
            // Normal non-ice physics
            movementController.ClampFallSpeed();
            
            if (!collisionController.CheckGroundBelow())
                collisionController.SwitchToBounceMaterial();
            else
                collisionController.SwitchToNormalMaterial();
                
            movementController.ClampHorizontalVelocity();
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
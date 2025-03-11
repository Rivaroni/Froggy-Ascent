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
        if (isGrappling)
            return;
            
        collisionController.CheckGrounded();
        
        FlipSprite();
    }
    
    private void FixedUpdate()
    {
        if (isGrappling)
            return;
            
        HandlePendingJump();
        
        if (!icePhysicsController.IsOnIce())
        {
            movementController.ClampFallSpeed();
            
            if (!collisionController.CheckGroundBelow())
                collisionController.SwitchToBounceMaterial();
            else
                collisionController.SwitchToNormalMaterial();
                
            movementController.ClampHorizontalVelocity();
        }
    }
    
    private void HandlePendingJump()
    {
        if (jumpController.IsJumpPending())
        {
            Vector2 jumpVelocity = jumpController.GetPendingJumpVelocity();
            movementController.SetVelocity(jumpVelocity);
            
            icePhysicsController.SetOnIce(false);
            icePhysicsController.ResetIceVelocity();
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
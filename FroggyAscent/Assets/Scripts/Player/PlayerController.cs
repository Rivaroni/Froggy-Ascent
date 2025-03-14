using UnityEngine;

[ExecuteAlways]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public Transform canvasTransform;

    private PlayerMovementController movementController;
    private PlayerJumpController jumpController;
    private PlayerGrappleController grappleController;
    private PlayerCollisionController collisionController;
    private PlayerIcePhysicsController icePhysicsController;
    private PlayerInputController inputController;
    private PlayerJumpUIController jumpUIController;
    private PlayerJumpArcVisualizer jumpArcVisualizer;
    private PlayerAnimationController animationController;
    private PlayerModeController modeController;

    private Rigidbody2D rb;
    private Animator animator;
    private bool isGrappling = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
        grappleController = GetComponent<PlayerGrappleController>();
        collisionController = GetComponent<PlayerCollisionController>();
        icePhysicsController = GetComponent<PlayerIcePhysicsController>();
        inputController = GetComponent<PlayerInputController>();
        jumpUIController = GetComponent<PlayerJumpUIController>();
        jumpArcVisualizer = GetComponent<PlayerJumpArcVisualizer>();
        animationController = GetComponent<PlayerAnimationController>();
        modeController = GetComponent<PlayerModeController>();
    }

    private void Start()
    {
        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        
        int initialDirection = transform.localScale.x > 0 ? 1 : -1;
        if (jumpController != null)
            jumpController.SetDirection(initialDirection);
        if (grappleController != null)
            grappleController.SetDirection(initialDirection);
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
        }
        else if (icePhysicsController.IsOnIce())
        {
            // Ice physics are handled by the ice physics controller
        }
        else
        {
            if (rb.velocity.y < movementController.maxFallSpeed)
            {
                rb.velocity = new Vector2(rb.velocity.x, movementController.maxFallSpeed);
            }

            if (!collisionController.CheckGroundBelow())
                collisionController.SwitchToBounceMaterial();
            else
                collisionController.SwitchToNormalMaterial();

            rb.velocity = new Vector2(
                Mathf.Clamp(rb.velocity.x, -movementController.maxBounceHorizontalVelocity, movementController.maxBounceHorizontalVelocity),
                rb.velocity.y);
        }
    }

    private void FlipSprite()
    {
        if (!collisionController.IsGrounded())
            return;

        float effectiveInput;
        int currentDirection;
        
        bool isJumpMode = modeController.GetCurrentMode() == PlayerModeController.PlayerMode.Jump;
        
        if (isJumpMode && jumpController.IsChargingJump())
        {
            effectiveInput = jumpController.GetStoredHorizontalInput();
            currentDirection = jumpController.GetDirection();
            
            if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * currentDirection < 0)
            {
                transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
                jumpController.SetDirection(-currentDirection);
                
                if (grappleController != null)
                    grappleController.SetDirection(-currentDirection);
            }
        }
        else if (!isJumpMode && grappleController != null && grappleController.IsCharging())
        {
            effectiveInput = grappleController.GetStoredHorizontalInput();
            currentDirection = grappleController.GetDirection();
            
            if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * currentDirection < 0)
            {
                transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
                grappleController.SetDirection(-currentDirection);
                
                jumpController.SetDirection(-currentDirection);
            }
        }
        else
        {
            effectiveInput = movementController.GetHorizontalInput();
            currentDirection = transform.localScale.x > 0 ? 1 : -1;
            
            if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * currentDirection < 0)
            {
                transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
                
                jumpController.SetDirection(-currentDirection);
                if (grappleController != null)
                    grappleController.SetDirection(-currentDirection);
            }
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
    if (isGrappling != grappling)
    {
        isGrappling = grappling;

        if (grappling)
        {
            if (jumpController != null && jumpController.IsChargingJump())
            {
                jumpController.CancelJumpCharge();
            }
        }
        else
        {
            if (grappleController != null)
            {
                int grappleDirection = grappleController.GetDirection();
                bool needsFlip = false;
                
                if ((transform.localScale.x > 0 && grappleDirection < 0) || 
                    (transform.localScale.x < 0 && grappleDirection > 0))
                {
                    transform.localScale = new Vector3(
                        -transform.localScale.x, 
                        transform.localScale.y, 
                        transform.localScale.z);
                    
                    needsFlip = true;
                }
                
                if (needsFlip && canvasTransform != null)
                {
                    canvasTransform.localScale = new Vector3(
                        -transform.localScale.x, 
                        canvasTransform.localScale.y, 
                        canvasTransform.localScale.z);
                }
                
                if (jumpController != null)
                {
                    jumpController.SetDirection(grappleDirection);
                }
            }
        }
    }
}
}
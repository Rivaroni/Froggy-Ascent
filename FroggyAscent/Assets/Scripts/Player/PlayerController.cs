using UnityEngine;

[ExecuteAlways]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public Transform canvasTransform;

    private PlayerMovementController movementController;
    private PlayerJumpController jumpController;
    private PlayerCollisionController collisionController;
    private PlayerIcePhysicsController icePhysicsController;
    private PlayerInputController inputController;
    private PlayerJumpUIController jumpUIController;
    private PlayerJumpArcVisualizer jumpArcVisualizer;
    private PlayerAnimationController animationController;
    private PlayerGrappleController grappleController;

    private Rigidbody2D rb;
    private Animator animator;
    private bool isGrappling = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
        collisionController = GetComponent<PlayerCollisionController>();
        icePhysicsController = GetComponent<PlayerIcePhysicsController>();
        inputController = GetComponent<PlayerInputController>();
        jumpUIController = GetComponent<PlayerJumpUIController>();
        jumpArcVisualizer = GetComponent<PlayerJumpArcVisualizer>();
        animationController = GetComponent<PlayerAnimationController>();
        grappleController = GetComponent<PlayerGrappleController>();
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
    
    if (jumpController.IsChargingJump())
    {
        effectiveInput = jumpController.GetStoredHorizontalInput();
        currentDirection = jumpController.GetDirection();
        
        if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * currentDirection < 0)
        {
            transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
            jumpController.SetDirection(-currentDirection);
        }
    }
    else if (grappleController != null && grappleController.IsCharging())
    {
        effectiveInput = grappleController.GetStoredHorizontalInput();
        currentDirection = grappleController.GetDirection();
        
        if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * currentDirection < 0)
        {
            transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
            grappleController.SetDirection(-currentDirection);
        }
    }
    else
    {
        // Normal movement
        effectiveInput = movementController.GetHorizontalInput();
        currentDirection = transform.localScale.x > 0 ? 1 : -1;
        
        if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * currentDirection < 0)
        {
            transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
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
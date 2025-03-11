/*
 * Player Controller Refactoring - Phase 1
 * 
 * This is the first step in our incremental refactoring process:
 * 1. Extract jumping functionality to a dedicated controller (PlayerJumpController)
 * 2. Modify the original PlayerController to use this new component
 * 
 * The modified PlayerController now:
 * - References and communicates with the PlayerJumpController
 * - Still handles movement, physics, collisions, etc.
 * - Manages state that needs to be shared between components
 * 
 * Future refactoring steps will extract more functionality into:
 * - PlayerMovementController
 * - PlayerCollisionController
 * - PlayerAnimationController
 * - PlayerIcePhysicsController
 * - PlayerInputController
 * - PlayerJumpUIController
 * - PlayerJumpArcVisualizer
 */

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

[ExecuteAlways]
public class PlayerController : MonoBehaviour
{
    [Header("Player Settings")]
    public float speed = 5f;
    public float rayLength = 2f;
    public int numberOfRays = 3;
    public float raySpread = 0.4f;
    public LayerMask groundLayer;
    public Transform groundCheckPoint;
    public PhysicsMaterial2D bounceMat;
    public float maxBounceHorizontalVelocity = 10f;
    public PhysicsMaterial2D normalMat;

    [Header("Ice Physics Settings")]
    public bool isOnIce = false;
    public float iceAcceleration = 2f;
    public float iceDeceleration = 0.2f;
    public float minIceDeceleration = 0.5f;
    public float maxIceDeceleration = 5f;
    public float maxIceSpeed = 12f;
    public float iceTurnControl = 0.3f;
    private Vector2 iceVelocity;
    private bool wasOnIce;
    public float chargingDeceleration = 0.45f;
    private bool justLandedOnIce = false;

    public float movementSmoothing = 0.05f;

    public Vector2 groundCheckBoxSize = new Vector2(1f, 0.1f);
    public Vector2 groundCheckBoxOffset = new Vector2(0f, -0.5f);
    public float groundDetectionRadius = 0.5f;

    public Rigidbody2D rb;
    private Collider2D playerCollider;
    public bool isGrounded;
    public int direction = 1;
    private float horizontalInput;
    private Vector2 currentVelocity = Vector2.zero;
    private Animator animator;

    private static readonly string ANIM_GROUNDED = "Grounded";
    private static readonly string ANIM_HIT = "Hit";
    private static readonly string ANIM_IS_WALKING = "IsWalking";

    [Header("Jump UI")]
    public Transform canvasTransform;

    [Header("UI Controls")]
    public Button leftButton;
    public Button rightButton;
    public Button jumpButton;

    private bool isLeftPressed = false;
    private bool isRightPressed = false;

    [Header("Slope Settings")]
    public PhysicsMaterial2D slopeMat;
    public float slopeThreshold = 0.95f;
    public float slopeSlideForce = 10f;
    public bool onSlope = false;

    public bool debugControls = false;

    [Header("Falling Settings")]
    public float maxFallSpeed = -20f;

    public bool isGrappling = false;

    // Reference to the new PlayerJumpController
    private PlayerJumpController jumpController;

    void Awake()
    {
        // Get or add the jump controller
        jumpController = GetComponent<PlayerJumpController>();
        if (jumpController == null)
        {
            jumpController = gameObject.AddComponent<PlayerJumpController>();
        }
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();

        if (normalMat != null)
        {
            playerCollider.sharedMaterial = normalMat;
        }

        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        if (groundCheckPoint == null)
            groundCheckPoint = transform.Find("GroundCheck");

        SetupButtonListeners();
    }

    void Update()
    {
        if(isGrappling)
            return;
        CheckGrounded();
        FlipSprite();

        HandleKeyboardInput();
        if (!debugControls)
            HandleButtonInput();
    }

    void FixedUpdate()
    {
        if(isGrappling)
            return;
            
        if (jumpController.JumpPending)
        {
            rb.velocity = jumpController.PendingJumpVelocity;
            jumpController.ResetJumpPending();
            isOnIce = false;
            iceVelocity = Vector2.zero;
            justLandedOnIce = false;
        }
        else if (isOnIce)
        {
            HandleIcePhysics();
        }
        else
        {
            if (wasOnIce)
            {
                rb.velocity = iceVelocity;
                iceVelocity = Vector2.zero;
            }
            if (rb.velocity.y < maxFallSpeed)
            {
                rb.velocity = new Vector2(rb.velocity.x, maxFallSpeed);
            }
            if (!CheckGroundBelow())
                SwitchToBounceMaterial();
            else
                SwitchToNormalMaterial();


            rb.velocity = new Vector2(Mathf.Clamp(rb.velocity.x, -maxBounceHorizontalVelocity, maxBounceHorizontalVelocity), rb.velocity.y);
        }

        wasOnIce = isOnIce;
    }

    void HandleIcePhysics()
    {
        float moveInput = horizontalInput;

        if (!wasOnIce)
        {
            iceVelocity = rb.velocity;
            float initialMomentum = Mathf.Abs(rb.velocity.x);
            maxIceSpeed = Mathf.Max(maxIceSpeed, initialMomentum * 1.2f);
        }

        if (jumpController.IsChargingJump)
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
                float acceleration = moveInput * dynamicAcceleration * Time.fixedDeltaTime;
                if (Mathf.Sign(moveInput) != Mathf.Sign(iceVelocity.x))
                {
                    float speedBasedTurnControl = iceTurnControl / (1f + Mathf.Abs(iceVelocity.x) * 0.2f);
                    acceleration *= speedBasedTurnControl;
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

        iceVelocity.x = Mathf.Clamp(iceVelocity.x, -maxIceSpeed, maxIceSpeed);
        iceVelocity.y = rb.velocity.y;
        rb.velocity = iceVelocity;
    }


    #region KEYBOARD CONTROLS
    // Keyboard controls are handled here

    void HandleKeyboardInput()
    {
        HandleMovement();
        // Use the new jump controller
        jumpController.HandleKeyboardJumpInput(isGrounded, onSlope, direction, bounceMat, isOnIce);
    }

    void HandleMovement()
    {
        if(isGrappling)
            return;
        if (onSlope)
        {
            horizontalInput = 0f;
            animator.SetBool(ANIM_IS_WALKING, false);
            return;
        }

        if (jumpController.IsChargingJump && isOnIce)
        {
            return;
        }

        if (jumpController.CurrentJumpForce == 0f && isGrounded && !jumpController.IsChargingJump)
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");
            Vector2 targetVelocity = new Vector2(horizontalInput * speed, rb.velocity.y);
            rb.velocity = Vector2.SmoothDamp(rb.velocity, targetVelocity, ref currentVelocity, movementSmoothing);
            animator.SetBool(ANIM_IS_WALKING, Mathf.Abs(horizontalInput) > 0.1f);
        }
        else
        {
            animator.SetBool(ANIM_IS_WALKING, false);
        }
    }
    #endregion

    #region DEBUG VISUALIZATION
    // Debug and visualization using Gizmos.
    void OnDrawGizmos()
    {
        if (groundCheckPoint != null)
        {
            Gizmos.color = Color.green;
            Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
            Gizmos.DrawWireCube(boxCenter, groundCheckBoxSize);
            Gizmos.DrawWireSphere(groundCheckPoint.position, groundDetectionRadius);
        }

        if (playerCollider != null)
        {
            float width = playerCollider.bounds.size.x;
            Vector2 center = transform.position;

            for (int i = 0; i < numberOfRays; i++)
            {
                float xOffset = (((float)i / (numberOfRays - 1)) - 0.5f) * raySpread * width;
                Vector2 rayStart = center + new Vector2(xOffset, 0);
                RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down, rayLength, groundLayer);

                Gizmos.color = hit ? Color.green : Color.red;
                Gizmos.DrawLine(rayStart, rayStart + Vector2.down * rayLength);
                if (hit)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawWireSphere(hit.point, 0.1f);
                }
            }
        }
    }
    #endregion

    #region UI
    // UI related methods

    void FlipSprite()
    {
        if (!isGrounded)
            return;

        float effectiveInput = jumpController.IsChargingJump ? jumpController.StoredHorizontalInput : horizontalInput;
        if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * direction < 0)
        {
            transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
            direction *= -1;
        }

        if (canvasTransform != null)
        {
            canvasTransform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
        }
    }
    #endregion

    #region GROUND AND COLLISION DETECTION

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Slippery"))
        {
            isOnIce = true;
            justLandedOnIce = true;
        }
        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            transform.parent = collision.transform;
        }

        if (collision.gameObject.CompareTag("Slope"))
        {
            jumpController.CancelJumpCharge();
        }

        // Debug.Log("Bounce collision detected - Playing hit animation");
        animator.SetBool(ANIM_HIT, true);
        animator.SetBool(ANIM_IS_WALKING, false);

        if (((1 << collision.gameObject.layer) & groundLayer) != 0 && !isOnIce && playerCollider.sharedMaterial != bounceMat)
        {
            // Debug.Log("Ground collision detected - Switching to normal material");
            SwitchToNormalMaterial();
            animator.SetBool(ANIM_HIT, false);
            return;
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        UnityEngine.Tilemaps.Tilemap tilemap = collision.gameObject.GetComponent<UnityEngine.Tilemaps.Tilemap>();

        if (collision.gameObject.CompareTag("Slope"))
        {
            jumpController.CancelJumpCharge();
            onSlope = true;
            if (slopeMat != null && playerCollider.sharedMaterial != slopeMat)
            {
                playerCollider.sharedMaterial = slopeMat;
            }
            foreach (ContactPoint2D contact in collision.contacts)
            {
                Vector2 slopeTangent = new Vector2(contact.normal.y, -contact.normal.x);
                if (Vector2.Dot(slopeTangent, Physics2D.gravity) < 0)
                    slopeTangent = -slopeTangent;
                rb.AddForce(slopeTangent * slopeSlideForce, ForceMode2D.Force);
            }
            animator.ResetTrigger("JumpStart");
            return;
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            transform.parent = null;
        }

        if (collision.gameObject.CompareTag("Slippery"))
        {
            isOnIce = false;
            justLandedOnIce = false;
        }

        jumpController.CancelJumpCharge();
    }


    private bool CheckGroundBelow()
    {
        float width = playerCollider.bounds.size.x;
        Vector2 center = transform.position;

        for (int i = 0; i < numberOfRays; i++)
        {
            float xOffset = (((float)i / (numberOfRays - 1)) - 0.5f) * raySpread * width;
            Vector2 rayStart = center + new Vector2(xOffset, 0);
            RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down, rayLength, groundLayer);

            Debug.DrawRay(rayStart, Vector2.down * rayLength, hit ? Color.green : Color.red);
            if (hit.collider != null)
            {
                float upwardDotProduct = Vector2.Dot(hit.normal, Vector2.up);
                if (upwardDotProduct > 0.7f)
                {
                    SwitchToNormalMaterial();
                    return true;
                }
            }
        }
        return false;
    }

    void CheckGrounded()
    {
        bool wasGrounded = isGrounded;

        Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
        Collider2D hit = Physics2D.OverlapBox(boxCenter, groundCheckBoxSize, 0f, groundLayer);

        if (hit != null && hit.gameObject.CompareTag("Slope"))
        {
            isGrounded = false;
            onSlope = true;
        }
        else
        {
            isGrounded = (hit != null);
            onSlope = false;
        }

        if (isGrounded && !jumpController.IsChargingJump)
        {
            animator.ResetTrigger("CancelJumpCharge");
        }

        if (isGrounded && onSlope && jumpController.IsChargingJump)
        {
            jumpController.CancelJumpCharge();
        }

        if (rb.velocity.y < 0)
        {
            bool groundBelow = CheckGroundBelow();
            if (groundBelow || isGrounded)
            {
                SwitchToNormalMaterial();
                return;
            }
            else if (!isGrounded && jumpController.IsJumping)
            {
                SwitchToBounceMaterial();
            }
        }

        if (isGrounded && !wasGrounded && !isOnIce)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            jumpController.ResetJumpState();
            SwitchToNormalMaterial();
            animator.SetBool(ANIM_HIT, false);
        }

        animator.SetBool(ANIM_GROUNDED, isGrounded);
    }

    private void SwitchToNormalMaterial()
    {
        if (isOnIce) return;

        if (normalMat != null && playerCollider.sharedMaterial != normalMat)
        {
            playerCollider.sharedMaterial = normalMat;
            // Debug.Log("Switched to normal material");
        }
    }

    private void SwitchToBounceMaterial()
    {
        if (isOnIce) return;

        if (bounceMat != null && playerCollider.sharedMaterial != bounceMat)
        {
            playerCollider.sharedMaterial = bounceMat;
            // Debug.Log("Switched to bounce material");
        }
    }
    #endregion

    #region MOBILE CONTROLS
    // All mobile controls are handled here

    void HandleButtonInput()
    {
        if (onSlope)
        {
            horizontalInput = 0f;
            animator.SetBool(ANIM_IS_WALKING, false);
        }
        else
        {
            horizontalInput = 0f;
            if (isLeftPressed) horizontalInput -= 1f;
            if (isRightPressed) horizontalInput += 1f;
        }

        if (jumpController.CurrentJumpForce == 0f && isGrounded && !jumpController.IsChargingJump)
        {
            Vector2 targetVelocity = new Vector2(horizontalInput * speed, rb.velocity.y);
            rb.velocity = Vector2.SmoothDamp(rb.velocity, targetVelocity, ref currentVelocity, movementSmoothing);
            animator.SetBool(ANIM_IS_WALKING, Mathf.Abs(horizontalInput) > 0.1f);
        }
        else
        {
            animator.SetBool(ANIM_IS_WALKING, false);
        }

        // Pass mobile input to jump controller
        jumpController.HandleMobileJumpInput(isGrounded, onSlope, direction, bounceMat, horizontalInput);
    }

    void SetupButtonListeners()
    {
        if (leftButton != null)
        {
            EventTrigger leftTrigger = leftButton.gameObject.GetComponent<EventTrigger>();
            if (leftTrigger == null)
                leftTrigger = leftButton.gameObject.AddComponent<EventTrigger>();

            var pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pointerDown.callback.AddListener((data) => { isLeftPressed = true; });
            leftTrigger.triggers.Add(pointerDown);

            var pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pointerUp.callback.AddListener((data) => { isLeftPressed = false; });
            leftTrigger.triggers.Add(pointerUp);
        }

        if (rightButton != null)
        {
            EventTrigger rightTrigger = rightButton.gameObject.GetComponent<EventTrigger>();
            if (rightTrigger == null)
                rightTrigger = rightButton.gameObject.AddComponent<EventTrigger>();

            var pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pointerDown.callback.AddListener((data) => { isRightPressed = true; });
            rightTrigger.triggers.Add(pointerDown);

            var pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pointerUp.callback.AddListener((data) => { isRightPressed = false; });
            rightTrigger.triggers.Add(pointerUp);
        }

        if (jumpButton != null)
        {
            EventTrigger jumpTrigger = jumpButton.gameObject.GetComponent<EventTrigger>();
            if (jumpTrigger == null)
                jumpTrigger = jumpButton.gameObject.AddComponent<EventTrigger>();

            var pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pointerDown.callback.AddListener((data) => { jumpController.StartMobileJumpCharge(horizontalInput); });
            jumpTrigger.triggers.Add(pointerDown);

            var pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pointerUp.callback.AddListener((data) => { jumpController.ExecuteJump(bounceMat); });
            jumpTrigger.triggers.Add(pointerUp);
        }
    }
    #endregion
}
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayController : MonoBehaviour
{
    [Header("Jump Mechanics")]
    [Tooltip("Maximum time (in seconds) the player can charge a jump.")]
    [SerializeField] private float maxJumpChargeTime = 2f;

    [Tooltip("Maximum vertical force applied when the jump is fully charged.")]
    [SerializeField] private float maxJumpForce = 20f;

    [Tooltip("Maximum horizontal force applied when the jump is fully charged.")]
    [SerializeField] private float maxJumpHorizontalForce = 10f;

    [Header("Movement Mechanics")]
    [Tooltip("Movement speed when the player moves left or right.")]
    [SerializeField] private float movementSpeed = 5f;

    [Header("Gravity Settings")]
    [Tooltip("Scale of gravity affecting the player.")]
    [SerializeField] private float gravityScale = 1f;

    [Header("Bounce Settings")]
    [Tooltip("Multiplier applied to the bounce force.")]
    [SerializeField] private float bounceMultiplier = 1.5f;

    [Header("Ground and Wall Detection")]
    [Tooltip("Transform representing the ground check position.")]
    [SerializeField] private Transform groundCheck;

    [Tooltip("Radius of the ground check.")]
    [SerializeField] private float groundCheckRadius = 0.1f;

    [Tooltip("Layers considered as ground and walls.")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Wall Detection")]
    [Tooltip("Transform representing the wall check position.")]
    [SerializeField] private Transform wallCheck;

    [Tooltip("Distance for wall detection raycast.")]
    [SerializeField] private float wallCheckDistance = 0.1f;

    [Header("Jump Arc Visualization")]
    [Tooltip("Number of points to visualize the jump arc.")]
    [SerializeField] private int jumpArcPoints = 20;

    [Tooltip("Color of the jump arc in the Scene view.")]
    [SerializeField] private Color jumpArcColor = Color.yellow;

    // ===========================
    // Private Variables
    // ===========================

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private float jumpChargeTimer = 0f;
    private bool isChargingJump = false;
    private bool isGrounded = false;

    private bool facingRight = true;

    private float jumpChargeHorizontalInput = 0f;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        rb.gravityScale = gravityScale;
    }

    // ===========================
    // Update Loop
    // ===========================

    private void Update()
    {
        HandleMovementInput();
        HandleJumpInput();
        HandleSpriteFlip();
    }

    // ===========================
    // FixedUpdate Loop
    // ===========================

    private void FixedUpdate()
    {
        DetectGround();
        DetectWalls();
    }

    // ===========================
    // Input Handling
    // ===========================

    private void HandleMovementInput()
    {
        if (isGrounded && !isChargingJump)
        {
            float horizontalInput = 0f;

            if (Input.GetKey(KeyCode.A))
            {
                horizontalInput = -1f;
            }
            else if (Input.GetKey(KeyCode.D))
            {
                horizontalInput = 1f;
            }

            rb.velocity = new Vector2(horizontalInput * movementSpeed, rb.velocity.y);
        }
    }

    private void HandleJumpInput()
    {

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded && !isChargingJump)
        {
            isChargingJump = true;
            jumpChargeTimer = 0f;
            jumpChargeHorizontalInput = 0f;

            rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        if (Input.GetKey(KeyCode.Space) && isChargingJump)
        {
            jumpChargeTimer += Time.deltaTime;

            if (jumpChargeTimer > maxJumpChargeTime)
            {
                jumpChargeTimer = maxJumpChargeTime;
            }

            if (Input.GetKey(KeyCode.A))
            {
                jumpChargeHorizontalInput = -1f;
            }
            else if (Input.GetKey(KeyCode.D))
            {
                jumpChargeHorizontalInput = 1f;
            }
            else
            {
                jumpChargeHorizontalInput = 0f;
            }
        }

        if (Input.GetKeyUp(KeyCode.Space) && isChargingJump)
        {
            isChargingJump = false;
            PerformJump();
        }
    }

    private void PerformJump()
    {
        float chargeRatio = jumpChargeTimer / maxJumpChargeTime;
        chargeRatio = Mathf.Clamp01(chargeRatio);

        float jumpForce = Mathf.Lerp(maxJumpForce * 0.5f, maxJumpForce, chargeRatio);

        float jumpHorizontalForce = jumpChargeHorizontalInput * Mathf.Lerp(0f, maxJumpHorizontalForce, chargeRatio);

        rb.velocity = new Vector2(jumpHorizontalForce, jumpForce);

        isGrounded = false;
    }

    // ===========================
    // Ground and Wall Detection
    // ===========================

    private void DetectGround()
    {
        // Check for any colliders overlapping the ground check position
        Collider2D[] colliders = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius, groundLayer);

        // If any collider is found, the player is grounded
        isGrounded = colliders.Length > 0;
    }

    private void DetectWalls()
    {
        Vector2 direction = facingRight ? Vector2.right : Vector2.left;

        RaycastHit2D hit = Physics2D.Raycast(wallCheck.position, direction, wallCheckDistance, groundLayer);

        if (hit.collider != null)
        {
            // Determine if the collision is with a wall based on the collision normal
            // Consider it a wall if the normal has a significant horizontal component
            if (Mathf.Abs(hit.normal.x) > 0.5f)
            {
                // Apply a bounce
                ApplyBounce(hit.normal);
            }
        }
    }

    // ===========================
    // Collision Handling
    // ===========================

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (((1 << collision.gameObject.layer) & groundLayer) != 0)
        {
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (Mathf.Abs(contact.normal.x) > 0.5f)
                {
                    ApplyBounce(contact.normal);
                }
            }
        }
    }

    private void ApplyBounce(Vector2 collisionNormal)
    {
        Vector2 incomingVelocity = rb.velocity;
        Vector2 bounceDirection = Vector2.Reflect(incomingVelocity, collisionNormal).normalized;

        float speed = incomingVelocity.magnitude * bounceMultiplier;

        rb.velocity = bounceDirection * speed;
    }

    // ===========================
    // Sprite Handling
    // ===========================

    private void HandleSpriteFlip()
    {
        if (rb.velocity.x > 0.1f && !facingRight)
        {
            facingRight = true;
            FlipSprite();
        }
        else if (rb.velocity.x < -0.1f && facingRight)
        {
            facingRight = false;
            FlipSprite();
        }
    }

    private void FlipSprite()
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (facingRight ? 1 : -1);
        transform.localScale = scale;
    }

    // ===========================
    // Gizmos for Visualization
    // ===========================

    private void OnDrawGizmosSelected()
    {
        // Draw ground check sphere
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        // Draw wall check ray
        if (wallCheck != null)
        {
            Gizmos.color = Color.blue;
            Vector2 direction = facingRight ? Vector2.right : Vector2.left;
            Gizmos.DrawLine(wallCheck.position, wallCheck.position + (Vector3)(direction * wallCheckDistance));
        }

        // Draw predicted jump arc
        if (isChargingJump)
        {
            DrawJumpArc();
        }
    }

    private void DrawJumpArc()
    {
        // Calculate the charge ratio (0 to 1)
        float chargeRatio = jumpChargeTimer / maxJumpChargeTime;
        chargeRatio = Mathf.Clamp01(chargeRatio);

        // Calculate the predicted jump forces
        float predictedJumpForce = Mathf.Lerp(maxJumpForce * 0.5f, maxJumpForce, chargeRatio);
        float predictedJumpHorizontalForce = jumpChargeHorizontalInput * Mathf.Lerp(0f, maxJumpHorizontalForce, chargeRatio);

        // Simulate the jump arc using physics equations
        Vector2 startPosition = transform.position;
        Vector2 initialVelocity = new Vector2(predictedJumpHorizontalForce, predictedJumpForce);
        float timeStep = 0.1f;
        Vector2 previousPoint = startPosition;

        Gizmos.color = jumpArcColor;

        for (int i = 1; i <= jumpArcPoints; i++)
        {
            float t = i * timeStep;
            Vector2 newPoint = startPosition + initialVelocity * t + 0.5f * Physics2D.gravity * rb.gravityScale * t * t;

            Gizmos.DrawLine(previousPoint, newPoint);
            previousPoint = newPoint;
        }
    }
}

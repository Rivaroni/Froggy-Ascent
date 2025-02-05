using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayController : MonoBehaviour {
    [Header("Jump Settings")]
    [SerializeField] private float maxJumpChargeTime = 1f;
    [SerializeField] private float minJumpForce = 8f;
    [SerializeField] private float maxJumpForce = 25f;
    [SerializeField] private float maxJumpHorizontalForce = 22f;
    [SerializeField] private float minJumpHorizontalForce = 18f;
    [SerializeField] private float horizontalForceMultiplier = 1f;
    [SerializeField] private float verticalForceMultiplier = 1f;
    
    [Header("Movement")]
    [SerializeField] private float movementSpeed = 5f;
    
    [Header("Gravity")]
    [SerializeField] private float gravityScale = 1f;
    
    [Header("Bounce Settings")]
    // When a wall is hit, we reflect the velocity, then apply a damping and an upward bias.
    [SerializeField] private float bounceFactor = 0.5f;      // Scales the magnitude of the reflected velocity.
    [SerializeField] private float minBounceSpeed = 5f;        // Minimum bounce speed.
    [SerializeField] private float maxBounceSpeed = 10f;       // Maximum bounce speed.
    [SerializeField] private float upwardBias = 1.0f;          // Added to the reflected direction to force an upward component.
    [SerializeField] private bool allowBounceWhenGrounded = false;
    [SerializeField] private float wallBounceAngleThreshold = 0.8f;
    
    [Header("Detection")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.1f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform wallCheck;
    [SerializeField] private float wallCheckDistance = 0.1f;
    
    [Header("Jump Arc Visualization")]
    [SerializeField] private int jumpArcPoints = 20;
    [SerializeField] private Color jumpArcColor = Color.yellow;
    
    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    float jumpChargeTimer;
    bool isChargingJump;
    bool isGrounded;
    bool facingRight = true;
    float jumpChargeHorizontalInput;
    
    void Start() {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb.gravityScale = gravityScale;
    }
    
    void Update() {
        HandleMovementInput();
        HandleJumpInput();
        HandleSpriteFlip();
    }
    
    void FixedUpdate() {
        DetectGround();
        if (!isGrounded)
            DetectWalls();
    }
    
    void HandleMovementInput() {
        if (isGrounded && !isChargingJump) {
            float horizontal = Input.GetAxisRaw("Horizontal");
            rb.velocity = new Vector2(horizontal * movementSpeed, rb.velocity.y);
        }
    }
    
    void HandleJumpInput() {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded && !isChargingJump) {
            isChargingJump = true;
            jumpChargeTimer = 0f;
            jumpChargeHorizontalInput = 0f;
            // Zero horizontal momentum to ensure a clean jump.
            rb.velocity = new Vector2(0, rb.velocity.y);
        }
        if (Input.GetKey(KeyCode.Space) && isChargingJump) {
            jumpChargeTimer += Time.deltaTime;
            if (jumpChargeTimer >= maxJumpChargeTime) {
                jumpChargeTimer = maxJumpChargeTime;
                isChargingJump = false;
                PerformJump();
                return;
            }
            float h = Input.GetAxisRaw("Horizontal");
            if (h != 0)
                jumpChargeHorizontalInput = Mathf.Sign(h);
        }
        if (Input.GetKeyUp(KeyCode.Space) && isChargingJump) {
            isChargingJump = false;
            PerformJump();
        }
    }
    
    void PerformJump() {
        float ratio = Mathf.Clamp01(jumpChargeTimer / maxJumpChargeTime);
        float verticalForce = Mathf.Lerp(minJumpForce, maxJumpForce, ratio) * verticalForceMultiplier;
        float horizontalForce = jumpChargeHorizontalInput * Mathf.Lerp(maxJumpHorizontalForce, minJumpHorizontalForce, ratio) * horizontalForceMultiplier;
        rb.velocity = new Vector2(horizontalForce, verticalForce);
        isGrounded = false;
    }
    
    void DetectGround() {
        Collider2D[] cols = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius, groundLayer);
        isGrounded = cols.Length > 0;
    }
    
    void DetectWalls() {
        if (isGrounded && !allowBounceWhenGrounded)
            return;
        Vector2 dir = facingRight ? Vector2.right : Vector2.left;
        RaycastHit2D hit = Physics2D.Raycast(wallCheck.position, dir, wallCheckDistance, groundLayer);
        if (hit.collider != null && Mathf.Abs(hit.normal.x) >= wallBounceAngleThreshold) {
            ApplyBounce(hit.normal);
        }
    }
    
    void OnCollisionEnter2D(Collision2D collision) {
        if (isGrounded && !allowBounceWhenGrounded)
            return;
        if (((1 << collision.gameObject.layer) & groundLayer) != 0) {
            foreach (ContactPoint2D contact in collision.contacts) {
                if (Mathf.Abs(contact.normal.x) >= wallBounceAngleThreshold) {
                    ApplyBounce(contact.normal);
                    break;
                }
            }
        }
    }
    
    // Bounce using reflection plus an upward bias.
    void ApplyBounce(Vector2 collisionNormal) {
        Vector2 incoming = rb.velocity;
        // Reflect the incoming velocity about the collision normal.
        Vector2 reflected = Vector2.Reflect(incoming, collisionNormal);
        // Mix in an upward component to ensure the bounce is upward.
        Vector2 bounceDir = (reflected + Vector2.up * upwardBias).normalized;
        // Scale the bounce speed based on current speed and clamp it.
        float bounceSpeed = Mathf.Clamp(incoming.magnitude * bounceFactor, minBounceSpeed, maxBounceSpeed);
        rb.velocity = bounceDir * bounceSpeed;
    }
    
    void HandleSpriteFlip() {
        if (!isGrounded)
            return;
        float h = Input.GetAxisRaw("Horizontal");
        if (h < 0 && facingRight) {
            facingRight = false;
            FlipSprite();
        } else if (h > 0 && !facingRight) {
            facingRight = true;
            FlipSprite();
        }
    }
    
    void FlipSprite() {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (facingRight ? 1 : -1);
        transform.localScale = scale;
    }
    
    void OnDrawGizmosSelected() {
        if (groundCheck != null) {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
        if (wallCheck != null) {
            Gizmos.color = Color.blue;
            Vector2 d = facingRight ? Vector2.right : Vector2.left;
            Gizmos.DrawLine(wallCheck.position, wallCheck.position + (Vector3)(d * wallCheckDistance));
        }
        if (isChargingJump)
            DrawJumpArc();
    }
    
    void DrawJumpArc() {
        float ratio = Mathf.Clamp01(jumpChargeTimer / maxJumpChargeTime);
        float predVert = Mathf.Lerp(minJumpForce, maxJumpForce, ratio) * verticalForceMultiplier;
        float predHoriz = jumpChargeHorizontalInput * Mathf.Lerp(maxJumpHorizontalForce, minJumpHorizontalForce, ratio) * horizontalForceMultiplier;
        Vector2 startPos = transform.position;
        Vector2 initVel = new Vector2(predHoriz, predVert);
        float step = 0.1f;
        Vector2 prev = startPos;
        Gizmos.color = jumpArcColor;
        for (int i = 1; i <= jumpArcPoints; i++) {
            float t = i * step;
            Vector2 next = startPos + initVel * t + 0.5f * Physics2D.gravity * rb.gravityScale * t * t;
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}

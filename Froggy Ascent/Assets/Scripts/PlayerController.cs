using UnityEngine;

[ExecuteAlways]
public class PlayerController : MonoBehaviour
{
    public float speed = 5f;
    public float maxJumpForce = 20f;
    public float minJumpForce = 5f;
    public float jumpChargeRate = 0.5f;
    public float bounceForce = 10f;
    public float maxHorizontalForce = 12f;
    public float verticalJumpMultiplier = 0.8f;
    public int arcPoints = 30;
    public bool alwaysShowArcPreview = false;
    [Range(0f, 1f)]
    public float previewChargeRatio = 0.0f;
    public float horizontalJumpMultiplier = 1f;
    public float baseHorizontalVelocity = 10f;
    public Color arcStartColor = Color.yellow;
    public Color arcEndColor = Color.red;
    public float rayLength = 0.1f;
    public LayerMask groundLayer;
    public Transform groundCheckPoint;
    public PhysicsMaterial2D bounceMat;
    public PhysicsMaterial2D normalMat;
    public float movementSmoothing = 0.05f;
    
    public Vector2 groundCheckBoxSize = new Vector2(1f, 0.1f);
    public Vector2 groundCheckBoxOffset = new Vector2(0f, -0.5f);
    public float groundDetectionRadius = 0.5f;
    
    public float minBounce = 0.1f;
    public float maxBounce = 1.0f;
    
    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private bool isGrounded;
    private int direction = 1;
    private float horizontalInput;
    private bool isJumping = false;
    private bool isChargingJump = false;
    private float jumpForce;
    private float storedHorizontalInput;
    private Vector2 currentVelocity = Vector2.zero;
    
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        if (normalMat != null)
            playerCollider.sharedMaterial = normalMat;
        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        if (groundCheckPoint == null)
        {
            groundCheckPoint = transform.Find("GroundCheck");
            if (groundCheckPoint == null)
            {
                GameObject check = new GameObject("GroundCheck");
                check.transform.parent = transform;
                check.transform.localPosition = groundCheckBoxOffset;
                groundCheckPoint = check.transform;
            }
        }
    }
    
    void Update()
    {
        CheckGrounded();
        FlipSprite();
        HandleJump();
        HandleMovement();
    }
    
    void CheckGrounded()
    {
        bool wasGrounded = isGrounded;
        Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
        Collider2D hit = Physics2D.OverlapBox(boxCenter, groundCheckBoxSize, 0f, groundLayer);
        isGrounded = (hit != null);
        if (isGrounded && !wasGrounded)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            isJumping = false;
            if (normalMat != null)
                playerCollider.sharedMaterial = normalMat;
            if (bounceMat != null)
                bounceMat.bounciness = minBounce;
        }
        if (rb != null && rb.velocity.y < 0)
        {
            Collider2D hitCircle = Physics2D.OverlapCircle(groundCheckPoint.position, groundDetectionRadius, groundLayer);
            if (hitCircle != null && normalMat != null)
                playerCollider.sharedMaterial = normalMat;
        }
    }
    
    void HandleMovement()
    {
        if (jumpForce == 0f && isGrounded && !isChargingJump)
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");
            Vector2 targetVelocity = new Vector2(horizontalInput * speed, rb.velocity.y);
            rb.velocity = Vector2.SmoothDamp(rb.velocity, targetVelocity, ref currentVelocity, movementSmoothing);
        }
    }
    
    void HandleJump()
    {
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            isChargingJump = true;
            jumpForce = minJumpForce;
            storedHorizontalInput = Input.GetAxisRaw("Horizontal");
        }
        if (Input.GetButton("Jump") && isGrounded && isChargingJump)
        {
            jumpForce += jumpChargeRate;
            // Update stored horizontal input only if the current input is nonzero.
            float currentInput = Input.GetAxisRaw("Horizontal");
            if (!Mathf.Approximately(currentInput, 0f))
                storedHorizontalInput = currentInput;
            if (rb != null)
                rb.velocity = new Vector2(0f, rb.velocity.y);
            if (bounceMat != null)
            {
                float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
                bounceMat.bounciness = Mathf.Lerp(minBounce, maxBounce, r);
                playerCollider.sharedMaterial = bounceMat;
            }
            jumpForce = Mathf.Clamp(jumpForce, minJumpForce, maxJumpForce);
        }
        if ((Input.GetButtonUp("Jump") || jumpForce >= maxJumpForce) && isChargingJump)
        {
            isJumping = true;
            float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
            float verticalVelocity = Mathf.Lerp(minJumpForce * verticalJumpMultiplier, maxJumpForce * verticalJumpMultiplier, r);
            float horizontalVelocity = storedHorizontalInput * ((r < 0.5f) 
                ? Mathf.Lerp(0, baseHorizontalVelocity * horizontalJumpMultiplier, r / 0.5f) 
                : baseHorizontalVelocity * horizontalJumpMultiplier);
            if (rb != null)
                rb.velocity = new Vector2(horizontalVelocity, verticalVelocity);
            jumpForce = 0f;
            isChargingJump = false;
        }
    }
    
    void FlipSprite()
    {
        if (horizontalInput * direction < 0)
        {
            transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
            direction *= -1;
        }
    }
    
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isGrounded && isJumping)
        {
            if (bounceMat != null)
                playerCollider.sharedMaterial = bounceMat;
        }
    }
    
    void OnDrawGizmos()
    {
        if (groundCheckPoint != null)
        {
            Gizmos.color = Color.green;
            Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
            Gizmos.DrawWireCube(boxCenter, groundCheckBoxSize);
            Gizmos.DrawWireSphere(groundCheckPoint.position, groundDetectionRadius);
        }
        bool showArc = (isGrounded && isChargingJump) || alwaysShowArcPreview;
        if (!showArc)
            return;
        float usedJumpForce = isChargingJump ? jumpForce : Mathf.Lerp(minJumpForce, maxJumpForce, previewChargeRatio);
        float previewHorizontalInput = horizontalInput;
        if (!isChargingJump && Mathf.Approximately(previewHorizontalInput, 0f))
            previewHorizontalInput = 1f;
        float initVelX = previewHorizontalInput * baseHorizontalVelocity * horizontalJumpMultiplier;
        float initVelY = usedJumpForce * verticalJumpMultiplier;
        float gravityScale = (rb != null) ? rb.gravityScale : 1f;
        float gravity = gravityScale * Physics2D.gravity.y;
        Vector3 start = transform.position;
        float landingY = start.y;
        if (playerCollider != null)
            landingY = start.y - playerCollider.bounds.extents.y;
        float a = 0.5f * gravity;
        float b = initVelY;
        float c = start.y - landingY;
        float flightTime = 0f;
        float discriminant = b * b - 4f * a * c;
        if (discriminant >= 0f)
        {
            float sqrtDisc = Mathf.Sqrt(discriminant);
            float t1 = (-b - sqrtDisc) / (2f * a);
            float t2 = (-b + sqrtDisc) / (2f * a);
            flightTime = (t1 > 0) ? t1 : t2;
        }
        Vector3 prev = start;
        for (int i = 1; i <= arcPoints; i++)
        {
            float t = (i / (float)arcPoints) * flightTime;
            Vector3 pos = start + new Vector3(initVelX * t, initVelY * t + 0.5f * gravity * t * t, 0);
            float colorRatio = i / (float)arcPoints;
            Gizmos.color = Color.Lerp(arcStartColor, arcEndColor, colorRatio);
            Gizmos.DrawLine(prev, pos);
            prev = pos;
        }
    }
}

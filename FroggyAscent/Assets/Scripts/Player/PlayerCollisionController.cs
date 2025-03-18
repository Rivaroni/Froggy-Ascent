using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlayerCollisionController : MonoBehaviour
{
    [Header("Ground Detection")]
    public float rayLength = 2f;
    public int numberOfRays = 5; // Increased from 3 to 5 for better edge detection
    public float raySpread = 0.4f;
    public LayerMask groundLayer;
    public Transform groundCheckPoint;
    public Vector2 groundCheckBoxSize = new Vector2(1f, 0.1f);
    public Vector2 groundCheckBoxOffset = new Vector2(0f, -0.5f);
    public float groundDetectionRadius = 0.5f;
    
    [Header("Physics Materials")]
    public PhysicsMaterial2D bounceMat;
    public PhysicsMaterial2D normalMat;
    public PhysicsMaterial2D slopeMat;
    
    [Header("Slope Settings")]
    public float slopeThreshold = 0.95f;
    public float slopeSlideForce = 10f;
    public float minBounce = 0.1f;
    public float maxBounce = 1.0f;
    
    [Header("Edge Detection Settings")]
    public float edgeCheckRadius = 0.2f; // New setting for edge detection
    public float landingVelocityThreshold = -2f; // New setting for detecting landing
    public float edgeLandingGracePeriod = 0.1f; // Grace period after hitting edge
    
    private bool isGrounded;
    private bool isOnIce;
    private bool onSlope;
    private bool isJumping;
    private bool isNearEdge; // New flag for edge detection
    private float edgeGraceTimer; // New timer for edge grace period
    
    private Collider2D playerCollider;
    private Rigidbody2D rb;
    private PlayerAnimationController animationController;
    private PlayerJumpController jumpController;
    private PlayerMovementController movementController;
    private PlayerIcePhysicsController icePhysicsController;
    
    private void Awake()
    {
        playerCollider = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();
        animationController = GetComponent<PlayerAnimationController>();
        jumpController = GetComponent<PlayerJumpController>();
        movementController = GetComponent<PlayerMovementController>();
        icePhysicsController = GetComponent<PlayerIcePhysicsController>();
        edgeGraceTimer = 0f;
    }
    
    private void Start()
    {
        if (normalMat != null)
        {
            playerCollider.sharedMaterial = normalMat;
        }
        
        if (groundCheckPoint == null)
            groundCheckPoint = transform.Find("GroundCheck");
    }
    
    private void Update()
    {
        // Update edge grace timer
        if (edgeGraceTimer > 0)
        {
            edgeGraceTimer -= Time.deltaTime;
        }
    }
    
    public void CheckGrounded()
    {
        bool wasGrounded = isGrounded;
        bool wasOnEdge = isNearEdge;
        
        // Check if player is on the ground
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

        // Additional check for ice physics
        if (icePhysicsController.IsOnIce())
        {
            if (!isGrounded && wasGrounded && Mathf.Abs(rb.velocity.y) < 0.2f)
            {
                RaycastHit2D iceCheck = Physics2D.Raycast(transform.position, Vector2.down, 0.3f);
                if (iceCheck.collider != null && iceCheck.collider.CompareTag("Slippery"))
                {
                    isGrounded = true;
                }
            }
        }
        
        // Check if player is near an edge
        isNearEdge = CheckIfNearEdge();
        
        // Special handling for landing near edge
        if (!wasGrounded && isGrounded && isNearEdge)
        {
            // If we're landing and near an edge, start the grace period
            if (rb.velocity.y < landingVelocityThreshold)
            {
                edgeGraceTimer = edgeLandingGracePeriod;
                // Immediately switch to normal material while in grace period
                SwitchToNormalMaterial(true);
            }
        }
        
        animationController.SetGrounded(isGrounded);
        
        if (isGrounded && !jumpController.IsChargingJump())
        {
            animationController.ResetCancelJumpChargeTrigger();
        }
        
        if (isGrounded && onSlope && jumpController.IsChargingJump())
        {
            jumpController.CancelJumpCharge();
        }
        
        // Check for falling and ground below
        if (rb.velocity.y < 0)
        {
            bool groundBelow = CheckGroundBelow();
            if (groundBelow || isGrounded)
            {
                SwitchToNormalMaterial(false);
                return;
            }
            else if (!isGrounded && isJumping && edgeGraceTimer <= 0)
            {
                // Only apply bounce material if not in grace period
                SwitchToBounceMaterial();
            }
        }
        
        // Update other controllers
        jumpController.SetGroundedState(isGrounded);
        movementController.SetGroundedState(isGrounded);
        movementController.SetOnSlope(onSlope);
        
        // When first landing and not on ice
        if (isGrounded && !wasGrounded && !isOnIce)
        {
            // Immediately zero out horizontal velocity on landing to prevent sliding
            rb.velocity = new Vector2(0f, rb.velocity.y);
            isJumping = false;
            
            if (jumpController.IsChargingJump())
            {
                jumpController.CancelJumpCharge();
            }
            
            SwitchToNormalMaterial(false);
            animationController.SetHit(false);
            
            if (bounceMat != null)
                bounceMat.bounciness = minBounce;
        }
    }
    
    // New method to check if player is near an edge
    private bool CheckIfNearEdge()
    {
        if (!isGrounded) return false;
        
        Vector2 centerPoint = (Vector2)transform.position + groundCheckBoxOffset;
        float width = playerCollider.bounds.size.x * 0.8f; // Use 80% of the width
        
        // Check points at the left and right edges of the player
        Vector2 leftPoint = centerPoint - new Vector2(width/2, 0);
        Vector2 rightPoint = centerPoint + new Vector2(width/2, 0);
        
        // Check if the ground is present below these points
        bool groundAtLeft = Physics2D.CircleCast(leftPoint, edgeCheckRadius, Vector2.down, 0.2f, groundLayer);
        bool groundAtRight = Physics2D.CircleCast(rightPoint, edgeCheckRadius, Vector2.down, 0.2f, groundLayer);
        
        // We're near an edge if one side has ground and the other doesn't
        return (groundAtLeft && !groundAtRight) || (!groundAtLeft && groundAtRight);
    }
    
    public bool CheckGroundBelow()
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
                    // Edge case: if we're in edge grace period, force normal material
                    if (edgeGraceTimer > 0)
                    {
                        SwitchToNormalMaterial(true);
                    }
                    else
                    {
                        SwitchToNormalMaterial(false);
                    }
                    return true;
                }
            }
        }
        return false;
    }
    
    // Modified to accept a force parameter to override edge checks
    public void SwitchToNormalMaterial(bool force = false)
    {
        if (isOnIce) return;
        
        // Don't switch if we're jumping up with bounce material, unless forced
        if (!force && jumpController.IsJumping() && !isGrounded && rb.velocity.y > 0) return;
        
        if (normalMat != null && playerCollider.sharedMaterial != normalMat)
        {
            playerCollider.sharedMaterial = normalMat;
        }
    }
    
    public void SwitchToBounceMaterial()
    {
        // Skip if we're on ice or in edge grace period
        if (isOnIce || edgeGraceTimer > 0) return;
        
        if (bounceMat != null && playerCollider.sharedMaterial != bounceMat)
        {
            playerCollider.sharedMaterial = bounceMat;
        }
    }
    
    public void SwitchToSlopeMaterial()
    {
        if (slopeMat != null && playerCollider.sharedMaterial != slopeMat)
        {
            playerCollider.sharedMaterial = slopeMat;
        }
    }
    
    public void ApplyBounceMaterial(float bounciness)
    {
        // Skip if we're on ice or in edge grace period
        if (isOnIce || edgeGraceTimer > 0) return;
        
        if (bounceMat != null)
        {
            bounceMat.bounciness = bounciness;
            playerCollider.sharedMaterial = bounceMat;
        }
    }
    
    public void SetBounciness(float bounciness)
    {
        if (bounceMat != null)
        {
            bounceMat.bounciness = bounciness;
        }
    }
    
    private void OnCollisionEnter2D(Collision2D collision)
{
    if (collision.gameObject.CompareTag("Slippery"))
    {
        isOnIce = true;
        movementController.SetOnIce(true);
        
        PlayerIcePhysicsController iceController = GetComponent<PlayerIcePhysicsController>();
        if (iceController != null)
        {
            iceController.SetOnIce(true, true);
        }
    }
    
    if (collision.gameObject.CompareTag("MovingPlatform"))
    {
        transform.parent = collision.transform;
    }
    
    if (collision.gameObject.CompareTag("Slope"))
    {
        jumpController.CancelJumpCharge();
    }
    
    // Check for landing with downward velocity
    bool isLanding = rb.velocity.y < landingVelocityThreshold;
    
    // Always set hit animation first
    animationController.SetHit(true);
    animationController.SetWalking(false);

    // Debug collision
    //Debug.Log($"Collision with {collision.gameObject.name}, velocity: {rb.velocity}, material: {playerCollider.sharedMaterial?.name ?? "none"}");

    if (((1 << collision.gameObject.layer) & groundLayer) != 0)
    {
        // Determine if this is a wall collision or floor collision
        bool isWallCollision = false;
        bool isFloorCollision = false;
        
        foreach (ContactPoint2D contact in collision.contacts)
        {
            float upDot = Vector2.Dot(contact.normal, Vector2.up);
            float sideDot = Vector2.Dot(contact.normal, Vector2.right);
            
            if (Mathf.Abs(upDot) < 0.3f && Mathf.Abs(sideDot) > 0.7f)
            {
                isWallCollision = true;
//                Debug.Log("Wall collision detected");
            }
            
            if (upDot > 0.7f)
            {
                isFloorCollision = true;
             //   Debug.Log("Floor collision detected");
            }
        }
        
        // Check if we're colliding with a grappling momentum
        PlayerGrappleController grappleController = GetComponent<PlayerGrappleController>();
        bool justReleasedGrapple = grappleController != null && rb.velocity.magnitude > 8f;
        
        // For wall collisions or just after grapple release, keep the hit animation
        if (isWallCollision || justReleasedGrapple)
        {
            //Debug.Log("Keeping hit animation for wall or post-grapple collision");
            // Keep hit animation on and ensure bounce material is applied
            SwitchToBounceMaterial();
            return;
        }
        
        // Only reset hit animation for floor collisions when not bouncing
        if (isFloorCollision && !isOnIce && playerCollider.sharedMaterial != bounceMat)
        {
            SwitchToNormalMaterial(true);
            animationController.SetHit(false);
            
            // If it's an edge landing, start grace period
            if (isLanding && CheckIfNearEdge())
            {
                edgeGraceTimer = edgeLandingGracePeriod;
            }
            
            return;
        }
    }
}
    
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Slope"))
        {
            jumpController.CancelJumpCharge();
            onSlope = true;
            movementController.SetOnSlope(true);
            
            SwitchToSlopeMaterial();
            
            foreach (ContactPoint2D contact in collision.contacts)
            {
                Vector2 slopeTangent = new Vector2(contact.normal.y, -contact.normal.x);
                if (Vector2.Dot(slopeTangent, Physics2D.gravity) < 0)
                    slopeTangent = -slopeTangent;
                rb.AddForce(slopeTangent * slopeSlideForce, ForceMode2D.Force);
            }
            
            animationController.ResetJumpStartTrigger();
        }
    }
    
    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            transform.parent = null;
        }
        
        if (collision.gameObject.CompareTag("Slippery"))
        {
            isOnIce = false;
            movementController.SetOnIce(false);
            
            PlayerIcePhysicsController iceController = GetComponent<PlayerIcePhysicsController>();
            if (iceController != null)
            {
                iceController.SetOnIce(false);
            }
        }
        
        if (collision.gameObject.CompareTag("Slope"))
        {
            onSlope = false;
            movementController.SetOnSlope(false);
        }
        
        if(!isGrounded)
        {
            jumpController.CancelJumpCharge();
        }
    }
    
    public bool IsGrounded() { return isGrounded; }
    public bool IsOnSlope() { return onSlope; }
    public bool IsOnIce() { return isOnIce; }
    public bool IsNearEdge() { return isNearEdge; } // New accessor
    
    public void SetOnIce(bool onIce) { isOnIce = onIce; }
    public void SetJumping(bool jumping) { isJumping = jumping; }
    
    private void OnDrawGizmos()
    {
        if (groundCheckPoint != null)
        {
            Gizmos.color = Color.green;
            Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
            Gizmos.DrawWireCube(boxCenter, groundCheckBoxSize);
            Gizmos.DrawWireSphere(groundCheckPoint.position, groundDetectionRadius);
        }
        
        if (playerCollider != null && Application.isPlaying)
        {
            // Draw ground check rays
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
            
            // Draw edge detection circles if in play mode
            if (isGrounded)
            {
                Vector2 centerPoint = (Vector2)transform.position + groundCheckBoxOffset;
                float checkWidth = playerCollider.bounds.size.x * 0.8f;
                
                Vector2 leftPoint = centerPoint - new Vector2(checkWidth/2, 0);
                Vector2 rightPoint = centerPoint + new Vector2(checkWidth/2, 0);
                
                bool groundAtLeft = Physics2D.CircleCast(leftPoint, edgeCheckRadius, Vector2.down, 0.2f, groundLayer);
                bool groundAtRight = Physics2D.CircleCast(rightPoint, edgeCheckRadius, Vector2.down, 0.2f, groundLayer);
                
                Gizmos.color = groundAtLeft ? Color.green : Color.red;
                Gizmos.DrawWireSphere(leftPoint + Vector2.down * 0.1f, edgeCheckRadius);
                
                Gizmos.color = groundAtRight ? Color.green : Color.red;
                Gizmos.DrawWireSphere(rightPoint + Vector2.down * 0.1f, edgeCheckRadius);
                
                if (isNearEdge)
                {
                    Gizmos.color = edgeGraceTimer > 0 ? Color.yellow : Color.magenta;
                    Gizmos.DrawWireCube(centerPoint, new Vector2(playerCollider.bounds.size.x, 0.05f));
                }
            }
        }
    }
}
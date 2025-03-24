using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlayerCollisionController : MonoBehaviour
{
    [Header("Ground Detection")]
    public float rayLength = 2f;
    public int numberOfRays = 5;
    public float raySpread = 0.4f;
    public float groundDetectionRadius = 0.1f;
    public LayerMask groundLayer;
    public Transform groundCheckPoint;
    public Vector2 groundCheckBoxSize = new Vector2(1f, 0.1f);
    public Vector2 groundCheckBoxOffset = new Vector2(0f, -0.5f);
    
    [Header("Wall Detection")]
    public float wallCheckDistance = 0.1f;
    public int wallRayCount = 3;
    public float wallRaySpacing = 0.2f;
    
    [Header("Ceiling Detection")]
    public float ceilingCheckDistance = 0.15f;
    public int ceilingRayCount = 3;
    public float ceilingRaySpacing = 0.2f;
    
    [Header("Physics Materials")]
    public PhysicsMaterial2D bounceMat;
    public PhysicsMaterial2D normalMat;
    public PhysicsMaterial2D slopeMat;
    
    [Header("Slope Settings")]
    public float slopeThreshold = 0.95f;
    public float slopeSlideForce = 10f;
    public float minBounce = 0.1f;
    public float maxBounce = 1.0f;
    
    private bool isGrounded;
    private bool isOnIce;
    private bool onSlope;
    private bool isJumping;
    private bool isCollidingWithWall;
    private bool collidingLeft;
    private bool collidingRight;
    private bool wasJumping;
    private bool forceVerticalJumpMode;
    private bool isCollidingWithCeiling;
    private bool ceilingHitDetected;
    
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
    CheckWallCollision();
    ceilingHitDetected = CheckCeilingCollision();
    
    if (jumpController.IsJumping() && (jumpController.IsVerticalJump() || forceVerticalJumpMode))
    {
        if (ceilingHitDetected)
        {
            SwitchToBounceMaterial();
            animationController.SetHit(true);
        }
        else
        {
            ForceNormalMaterial();
            
            if (rb != null && isCollidingWithWall)
            {
                Vector2 currentVel = rb.velocity;
                rb.velocity = new Vector2(0f, currentVel.y);
            }
        }
    }
    else if (isCollidingWithWall && !isGrounded)
    {
        animationController.SetHit(true);
        SwitchToBounceMaterial();
    }
    
    if (isGrounded && forceVerticalJumpMode)
    {
        forceVerticalJumpMode = false;
    }
    
    wasJumping = jumpController.IsJumping();
}

private void LateUpdate()
{
    if ((jumpController.IsVerticalJump() || forceVerticalJumpMode) && !ceilingHitDetected)
    {
        ForceNormalMaterial();
    }
}
    
    public void CheckGrounded()
    {
        bool wasGrounded = isGrounded;
        
        Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
        bool hitGround = false;
        
        Vector2 boxLeft = boxCenter - new Vector2(groundCheckBoxSize.x / 2, 0);
        Vector2 boxRight = boxCenter + new Vector2(groundCheckBoxSize.x / 2, 0);
        
        float dynamicDistance = 0.15f;
        if (rb.velocity.y < -1f)
        {
            dynamicDistance = 0.15f + (Mathf.Abs(rb.velocity.y) * 0.05f);
        }
        
        RaycastHit2D hitCenter = Physics2D.CircleCast(boxCenter, groundDetectionRadius, Vector2.down, dynamicDistance, groundLayer);
        RaycastHit2D hitLeft = Physics2D.CircleCast(boxLeft, groundDetectionRadius, Vector2.down, dynamicDistance, groundLayer);
        RaycastHit2D hitRight = Physics2D.CircleCast(boxRight, groundDetectionRadius, Vector2.down, dynamicDistance, groundLayer);
        
        bool validGroundFound = false;
        
        if (hitCenter.collider != null)
        {
            float upDot = Vector2.Dot(hitCenter.normal, Vector2.up);
            if (upDot > 0.7f) validGroundFound = true;
            else if (hitCenter.collider.CompareTag("Slope")) onSlope = true;
        }
        
        if (hitLeft.collider != null && !validGroundFound)
        {
            float upDot = Vector2.Dot(hitLeft.normal, Vector2.up);
            if (upDot > 0.7f) validGroundFound = true;
            else if (hitLeft.collider.CompareTag("Slope")) onSlope = true;
        }
        
        if (hitRight.collider != null && !validGroundFound)
        {
            float upDot = Vector2.Dot(hitRight.normal, Vector2.up);
            if (upDot > 0.7f) validGroundFound = true;
            else if (hitRight.collider.CompareTag("Slope")) onSlope = true;
        }
        
        if (validGroundFound)
        {
            isGrounded = true;
            hitGround = true;
            onSlope = false;
        }
        else if (onSlope)
        {
            isGrounded = false;
            hitGround = true;
        }
        else
        {
            isGrounded = false;
            onSlope = false;
        }
        
        if (icePhysicsController.IsOnIce())
        {
            if (!isGrounded && wasGrounded && Mathf.Abs(rb.velocity.y) < 0.2f)
            {
                RaycastHit2D iceCheck = Physics2D.CircleCast(transform.position, groundDetectionRadius, Vector2.down, 0.3f);
                if (iceCheck.collider != null && iceCheck.collider.CompareTag("Slippery"))
                {
                    float upDot = Vector2.Dot(iceCheck.normal, Vector2.up);
                    if (upDot > 0.7f)
                    {
                        isGrounded = true;
                    }
                }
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
        
        bool groundBelow = CheckGroundBelow();
        
        if (rb.velocity.y < 0)
        {
            if (groundBelow || isGrounded)
            {
                if (!isCollidingWithWall)
                {
                    SwitchToNormalMaterial();
                }
            }
            else if (!isGrounded && isJumping)
            {
                if (jumpController.IsVerticalJump() && !isCollidingWithCeiling)
                {
                    SwitchToNormalMaterial();
                }
                else if (!jumpController.IsVerticalJump() || isCollidingWithCeiling)
                {
                    SwitchToBounceMaterial();
                }
            }
        }
        
        if (isCollidingWithWall && !isGrounded)
        {
            bool movingIntoWall = (collidingLeft && rb.velocity.x < -0.5f) || (collidingRight && rb.velocity.x > 0.5f);
            
            if (jumpController.IsVerticalJump() && !isCollidingWithCeiling)
            {
                SwitchToNormalMaterial();
            }
            else if (movingIntoWall && Mathf.Abs(rb.velocity.x) > 2f)
            {
                SwitchToBounceMaterial();
                animationController.SetHit(true);
            }
        }
        
        jumpController.SetGroundedState(isGrounded);
        movementController.SetGroundedState(isGrounded);
        movementController.SetOnSlope(onSlope);
        
        if (isGrounded && !wasGrounded && !isOnIce)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            isJumping = false;
            
            if (jumpController.IsChargingJump())
            {
                jumpController.CancelJumpCharge();
            }
            
            animationController.SetHit(false);
            
            if (!isCollidingWithWall)
            {
                SwitchToNormalMaterial();
            }
            
            if (bounceMat != null)
                bounceMat.bounciness = minBounce;
        }
    }
    
    public bool CheckGroundBelow()
    {
        float width = playerCollider.bounds.size.x;
        Vector2 center = transform.position;
        
        bool foundGround = false;
        float dynamicRayLength = rayLength;
        
        if (rb.velocity.y < -1f)
        {
            dynamicRayLength = rayLength + (Mathf.Abs(rb.velocity.y) * 0.15f);
        }
        
        for (int i = 0; i < numberOfRays; i++)
        {
            float xOffset = (((float)i / (numberOfRays - 1)) - 0.5f) * raySpread * width;
            Vector2 rayStart = center + new Vector2(xOffset, 0);
            RaycastHit2D hit = Physics2D.CircleCast(rayStart, groundDetectionRadius, Vector2.down, dynamicRayLength, groundLayer);
            
            Debug.DrawRay(rayStart, Vector2.down * dynamicRayLength, hit.collider ? Color.green : Color.red);
            
            if (hit.collider != null)
            {
                float upDot = Vector2.Dot(hit.normal, Vector2.up);
                if (upDot > 0.7f)
                {
                    foundGround = true;
                    if (hit.distance < 0.5f)
                    {
                        SwitchToNormalMaterial();
                    }
                    break;
                }
            }
        }
        
        if (!foundGround && rb.velocity.y < -1f)
        {
            Vector2 predictiveRayStart = center + new Vector2(0, 0);
            float predictiveLength = dynamicRayLength + (Mathf.Abs(rb.velocity.y) * 0.15f);
            float predictiveRadius = groundDetectionRadius * (1.0f + (Mathf.Abs(rb.velocity.y) * 0.1f));
            
            RaycastHit2D predictiveHit = Physics2D.CircleCast(predictiveRayStart, predictiveRadius, Vector2.down, predictiveLength, groundLayer);
            
            if (predictiveHit.collider != null)
            {
                float upDot = Vector2.Dot(predictiveHit.normal, Vector2.up);
                if (upDot > 0.7f)
                {
                    float distance = predictiveHit.distance;
                    if (distance < rayLength * 1.5f)
                    {
                        foundGround = true;
                        if (distance < 0.8f)
                        {
                            SwitchToNormalMaterial();
                        }
                    }
                }
            }
        }
        
        return foundGround;
    }
    
    private void CheckWallCollision()
    {
        collidingLeft = false;
        collidingRight = false;
        
        float height = playerCollider.bounds.size.y;
        Vector2 center = transform.position;
        
        for (int i = 0; i < wallRayCount; i++)
        {
            float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
            Vector2 rayStart = center + new Vector2(0, yOffset);
            RaycastHit2D hit = Physics2D.CircleCast(rayStart, groundDetectionRadius, Vector2.left, wallCheckDistance, groundLayer);
            
            Debug.DrawRay(rayStart, Vector2.left * wallCheckDistance, hit.collider ? Color.red : Color.yellow);
            
            if (hit.collider != null)
            {
                collidingLeft = true;
                break;
            }
        }
        
        for (int i = 0; i < wallRayCount; i++)
        {
            float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
            Vector2 rayStart = center + new Vector2(0, yOffset);
            RaycastHit2D hit = Physics2D.CircleCast(rayStart, groundDetectionRadius, Vector2.right, wallCheckDistance, groundLayer);
            
            Debug.DrawRay(rayStart, Vector2.right * wallCheckDistance, hit.collider ? Color.red : Color.yellow);
            
            if (hit.collider != null)
            {
                collidingRight = true;
                break;
            }
        }
        
        bool wasCollidingWithWall = isCollidingWithWall;
        isCollidingWithWall = collidingLeft || collidingRight;
        
        if (!wasCollidingWithWall && isCollidingWithWall && !isGrounded)
        {
            bool isVerticalJump = jumpController.IsVerticalJump();
            if (!isVerticalJump)
            {
                animationController.SetHit(true);
            }
            else
            {
                SwitchToNormalMaterial();
            }
        }
        
        if (isCollidingWithWall && !isGrounded)
        {
            bool movingIntoWall = (collidingLeft && rb.velocity.x < -1f) || (collidingRight && rb.velocity.x > 1f);
            
            if (jumpController.IsVerticalJump())
            {
                SwitchToNormalMaterial();
            }
            else if (movingIntoWall)
            {
                SwitchToBounceMaterial();
                animationController.SetHit(true);
            }
        }
    }

    private void ForceNormalMaterial()
    {
        if (isOnIce) return;
        
        if (normalMat != null && playerCollider.sharedMaterial != normalMat)
        {
            playerCollider.sharedMaterial = normalMat;
        }
    }
        
    private bool CheckCeilingCollision()
{
    if (rb.velocity.y <= 0) return false;
    
    float width = playerCollider.bounds.size.x;
    Vector2 center = (Vector2)transform.position + Vector2.up * playerCollider.bounds.extents.y;
    
    bool hitCeiling = false;
    
    for (int i = 0; i < ceilingRayCount; i++)
    {
        float xOffset = (((float)i / (ceilingRayCount - 1)) - 0.5f) * ceilingRaySpacing * width;
        Vector2 rayStart = center + new Vector2(xOffset, 0);
        RaycastHit2D hit = Physics2D.CircleCast(rayStart, groundDetectionRadius, Vector2.up, ceilingCheckDistance, groundLayer);
        
        if (hit.collider != null)
        {
            hitCeiling = true;
            isCollidingWithCeiling = true;
            
            if (jumpController.IsVerticalJump() || forceVerticalJumpMode)
            {
                SwitchToBounceMaterial();
                animationController.SetHit(true);
            }
            break;
        }
    }
    
    if (!hitCeiling)
    {
        isCollidingWithCeiling = false;
    }
    
    return hitCeiling;
}
    
    public void SwitchToNormalMaterial()
    {
        if (isOnIce) return;
        
        if (jumpController.IsJumping() && !isGrounded && rb.velocity.y > 0 && 
            !jumpController.IsVerticalJump() && !isCollidingWithWall) return;
        
        if (isCollidingWithWall && !jumpController.IsVerticalJump())
        {
            if ((collidingLeft && rb.velocity.x < -1f) || (collidingRight && rb.velocity.x > 1f))
            {
                return;
            }
        }
        
        if (jumpController.IsVerticalJump() && isCollidingWithCeiling)
        {
            return;
        }
        
        if (normalMat != null && playerCollider.sharedMaterial != normalMat)
        {
            playerCollider.sharedMaterial = normalMat;
        }
    }
    
   public void SwitchToBounceMaterial()
{
    if (isOnIce) return;
    
    if (jumpController != null && (jumpController.IsVerticalJump() || forceVerticalJumpMode) && !ceilingHitDetected) 
    {
        ForceNormalMaterial();
        return;
    }
    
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
        if (isOnIce) return;
        
        if (jumpController != null && jumpController.IsVerticalJump() && !isCollidingWithCeiling) 
        {
            SwitchToNormalMaterial();
            return;
        }
        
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
    
    public void ForceVerticalJumpMode(bool enable)
    {
        forceVerticalJumpMode = enable;
        
        if (enable && !isCollidingWithCeiling)
        {
            SwitchToNormalMaterial();
        }
    }
    
    public bool IsGrounded() { return isGrounded; }
    public bool IsOnSlope() { return onSlope; }
    public bool IsOnIce() { return isOnIce; }
    public bool IsCollidingWithWall() { return isCollidingWithWall; }
    public bool IsCollidingWithCeiling() { return isCollidingWithCeiling; }
    
    public void SetOnIce(bool onIce) { isOnIce = onIce; }
    public void SetJumping(bool jumping) { isJumping = jumping; }
    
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
        
        bool isVerticalJump = jumpController.IsVerticalJump();
        
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (Vector2.Dot(contact.normal, Vector2.down) > 0.7f && rb.velocity.y > 0)
            {
                isCollidingWithCeiling = true;
                if (isVerticalJump || forceVerticalJumpMode)
                {
                    SwitchToBounceMaterial();
                    animationController.SetHit(true);
                }
                break;
            }
        }
        
        if (!isGrounded && !isVerticalJump)
        {
            animationController.SetHit(true);
        }
        
        animationController.SetWalking(false);
        
        CheckWallCollision();
        
        if (((1 << collision.gameObject.layer) & groundLayer) != 0)
        {
            if (isCollidingWithWall && !isGrounded)
            {
                bool movingIntoWall = (collidingLeft && rb.velocity.x < -0.5f) || 
                                     (collidingRight && rb.velocity.x > 0.5f);
                
                if (isVerticalJump && !isCollidingWithCeiling)
                {
                    SwitchToNormalMaterial();
                    return;
                }
                else if (movingIntoWall && Mathf.Abs(rb.velocity.x) > 2f)
                {
                    SwitchToBounceMaterial();
                    return;
                }
            }
            
            if (rb.velocity.y < -5f && !isGrounded)
            {
                SwitchToBounceMaterial();
                return;
            }
            
            if (!isOnIce && !isCollidingWithWall)
            {
                SwitchToNormalMaterial();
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
        
        if (((1 << collision.gameObject.layer) & groundLayer) != 0 && 
            !isGrounded && jumpController.IsJumping())
        {
            bool isVerticalJump = jumpController.IsVerticalJump() || forceVerticalJumpMode;
            
            if (isVerticalJump && !isCollidingWithCeiling)
            {
                SwitchToNormalMaterial();
                
                if (rb != null)
                {
                    Vector2 currentVel = rb.velocity;
                    rb.velocity = new Vector2(0f, currentVel.y);
                }
            }
            else if (isCollidingWithWall && !isVerticalJump)
            {
                animationController.SetHit(true);
                SwitchToBounceMaterial();
            }
        }

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (Vector2.Dot(contact.normal, Vector2.down) > 0.7f && rb.velocity.y > 0)
            {
                isCollidingWithCeiling = true;
                if ((jumpController.IsVerticalJump() || forceVerticalJumpMode))
                {
                    SwitchToBounceMaterial();
                    animationController.SetHit(true);
                }
                break;
            }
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
        
        CheckWallCollision();
        
        if(!isGrounded)
        {
            jumpController.CancelJumpCharge();
        }
    }
    
    private void OnDrawGizmos()
    {
        if (groundCheckPoint != null)
        {
            Gizmos.color = Color.green;
            Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
            Gizmos.DrawWireCube(boxCenter, groundCheckBoxSize);
        }
        
        if (playerCollider != null && Application.isPlaying)
        {
            float width = playerCollider.bounds.size.x;
            float height = playerCollider.bounds.size.y;
            Vector2 center = transform.position;
            
            float dynamicRayLength = rayLength;
            float dynamicDetectionRadius = groundDetectionRadius;
            
            if (rb != null && rb.velocity.y < -1f)
            {
                dynamicRayLength = rayLength + (Mathf.Abs(rb.velocity.y) * 0.15f);
                dynamicDetectionRadius = groundDetectionRadius * (1.0f + (Mathf.Abs(rb.velocity.y) * 0.1f));
            }
            
            for (int i = 0; i < numberOfRays; i++)
            {
                float xOffset = (((float)i / (numberOfRays - 1)) - 0.5f) * raySpread * width;
                Vector2 rayStart = center + new Vector2(xOffset, 0);
                
                Gizmos.color = Color.red;
                Gizmos.DrawLine(rayStart, rayStart + Vector2.down * dynamicRayLength);
                
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(rayStart + Vector2.down * dynamicRayLength, dynamicDetectionRadius);
            }
            
            if (Application.isPlaying)
            {
                for (int i = 0; i < wallRayCount; i++)
                {
                    float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
                    Vector2 rayStart = center + new Vector2(0, yOffset);
                    
                    Gizmos.color = collidingLeft ? Color.red : Color.yellow;
                    Gizmos.DrawLine(rayStart, rayStart + Vector2.left * wallCheckDistance);
                    Gizmos.DrawWireSphere(rayStart + Vector2.left * wallCheckDistance, groundDetectionRadius);
                }
                
                for (int i = 0; i < wallRayCount; i++)
                {
                    float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
                    Vector2 rayStart = center + new Vector2(0, yOffset);
                    
                    Gizmos.color = collidingRight ? Color.red : Color.yellow;
                    Gizmos.DrawLine(rayStart, rayStart + Vector2.right * wallCheckDistance);
                    Gizmos.DrawWireSphere(rayStart + Vector2.right * wallCheckDistance, groundDetectionRadius);
                }
                
                Vector2 topCenter = (Vector2)transform.position + Vector2.up * playerCollider.bounds.extents.y;
                for (int i = 0; i < ceilingRayCount; i++)
                {
                    float xOffset = (((float)i / (ceilingRayCount - 1)) - 0.5f) * ceilingRaySpacing * width;
                    Vector2 rayStart = topCenter + new Vector2(xOffset, 0);
                    
                    Gizmos.color = isCollidingWithCeiling ? Color.magenta : Color.blue;
                    Gizmos.DrawLine(rayStart, rayStart + Vector2.up * ceilingCheckDistance);
                    Gizmos.DrawWireSphere(rayStart + Vector2.up * ceilingCheckDistance, groundDetectionRadius);
                }
                
                if (isCollidingWithWall)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireSphere(transform.position, 0.3f);
                }
                
                if (isCollidingWithCeiling)
                {
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawWireSphere(transform.position + Vector3.up * playerCollider.bounds.extents.y, 0.3f);
                }
                
                Vector2 predictiveRayStart = center;
                float predictiveLength = dynamicRayLength + (Mathf.Abs(rb.velocity.y) * 0.15f);
                
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(predictiveRayStart, predictiveRayStart + Vector2.down * predictiveLength);
                Gizmos.DrawWireSphere(predictiveRayStart + Vector2.down * predictiveLength, dynamicDetectionRadius * 1.5f);
            }
        }
    }
}
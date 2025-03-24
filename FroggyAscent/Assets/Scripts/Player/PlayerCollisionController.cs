using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlayerCollisionController : MonoBehaviour
{
    [Header("Ground Detection")]
    public float rayLength = 2f;
    public int numberOfRays = 5;
    public float raySpread = 0.4f;
    public LayerMask groundLayer;
    public Transform groundCheckPoint;
    public Vector2 groundCheckBoxSize = new Vector2(1f, 0.1f);
    public Vector2 groundCheckBoxOffset = new Vector2(0f, -0.5f);
    
    [Header("Wall Detection")]
    public float wallCheckDistance = 0.1f;
    public int wallRayCount = 3;
    public float wallRaySpacing = 0.2f;
    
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
    }
    
    public void CheckGrounded()
    {
        bool wasGrounded = isGrounded;
        
        Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
        bool hitGround = false;
        
        Vector2 boxLeft = boxCenter - new Vector2(groundCheckBoxSize.x / 2, 0);
        Vector2 boxRight = boxCenter + new Vector2(groundCheckBoxSize.x / 2, 0);
        
        RaycastHit2D hitCenter = Physics2D.Raycast(boxCenter, Vector2.down, 0.15f, groundLayer);
        RaycastHit2D hitLeft = Physics2D.Raycast(boxLeft, Vector2.down, 0.15f, groundLayer);
        RaycastHit2D hitRight = Physics2D.Raycast(boxRight, Vector2.down, 0.15f, groundLayer);
        
        if (hitCenter.collider != null || hitLeft.collider != null || hitRight.collider != null)
        {
            hitGround = true;
            
            if ((hitCenter.collider != null && hitCenter.collider.CompareTag("Slope")) ||
                (hitLeft.collider != null && hitLeft.collider.CompareTag("Slope")) ||
                (hitRight.collider != null && hitRight.collider.CompareTag("Slope")))
            {
                onSlope = true;
                isGrounded = false;
            }
            else
            {
                isGrounded = true;
                onSlope = false;
            }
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
                RaycastHit2D iceCheck = Physics2D.Raycast(transform.position, Vector2.down, 0.3f);
                if (iceCheck.collider != null && iceCheck.collider.CompareTag("Slippery"))
                {
                    isGrounded = true;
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
                SwitchToBounceMaterial();
            }
        }
        
        if (isCollidingWithWall && Mathf.Abs(rb.velocity.x) > 2f)
        {
            if ((collidingLeft && rb.velocity.x < -0.5f) || (collidingRight && rb.velocity.x > 0.5f))
            {
                SwitchToBounceMaterial();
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
            
            // Only reset Hit animation when we're grounded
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
        
        for (int i = 0; i < numberOfRays; i++)
        {
            float xOffset = (((float)i / (numberOfRays - 1)) - 0.5f) * raySpread * width;
            Vector2 rayStart = center + new Vector2(xOffset, 0);
            RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down, rayLength, groundLayer);
            
            Debug.DrawRay(rayStart, Vector2.down * rayLength, hit.collider ? Color.green : Color.red);
            
            if (hit.collider != null)
            {
                foundGround = true;
                break;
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
            RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.left, wallCheckDistance, groundLayer);
            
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
            RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.right, wallCheckDistance, groundLayer);
            
            Debug.DrawRay(rayStart, Vector2.right * wallCheckDistance, hit.collider ? Color.red : Color.yellow);
            
            if (hit.collider != null)
            {
                collidingRight = true;
                break;
            }
        }
        
        isCollidingWithWall = collidingLeft || collidingRight;
        
        if (isCollidingWithWall && !isGrounded)
        {
            if ((collidingLeft && rb.velocity.x < -1f) || (collidingRight && rb.velocity.x > 1f))
            {
                SwitchToBounceMaterial();
            }
        }
    }
    
    public void SwitchToNormalMaterial()
    {
        if (isOnIce) return;
        
        if (jumpController.IsJumping() && !isGrounded && rb.velocity.y > 0) return;
        
        if (isCollidingWithWall)
        {
            if ((collidingLeft && rb.velocity.x < -1f) || (collidingRight && rb.velocity.x > 1f))
            {
                return;
            }
        }
        
        if (normalMat != null && playerCollider.sharedMaterial != normalMat)
        {
            playerCollider.sharedMaterial = normalMat;
        }
    }
    
    public void SwitchToBounceMaterial()
    {
        if (isOnIce) return;
        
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
    
    public bool IsGrounded() { return isGrounded; }
    public bool IsOnSlope() { return onSlope; }
    public bool IsOnIce() { return isOnIce; }
    public bool IsCollidingWithWall() { return isCollidingWithWall; }
    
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
        
        // Always set Hit animation when colliding with anything
        if (!isGrounded)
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
                
                if (movingIntoWall && Mathf.Abs(rb.velocity.x) > 2f)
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
            
            for (int i = 0; i < numberOfRays; i++)
            {
                float xOffset = (((float)i / (numberOfRays - 1)) - 0.5f) * raySpread * width;
                Vector2 rayStart = center + new Vector2(xOffset, 0);
                bool hitGround = Physics2D.Raycast(rayStart, Vector2.down, rayLength, groundLayer);
                
                Gizmos.color = hitGround ? Color.green : Color.red;
                Gizmos.DrawLine(rayStart, rayStart + Vector2.down * rayLength);
            }
            
            if (Application.isPlaying)
            {
                for (int i = 0; i < wallRayCount; i++)
                {
                    float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
                    Vector2 rayStart = center + new Vector2(0, yOffset);
                    
                    Gizmos.color = collidingLeft ? Color.red : Color.yellow;
                    Gizmos.DrawLine(rayStart, rayStart + Vector2.left * wallCheckDistance);
                }
                
                for (int i = 0; i < wallRayCount; i++)
                {
                    float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
                    Vector2 rayStart = center + new Vector2(0, yOffset);
                    
                    Gizmos.color = collidingRight ? Color.red : Color.yellow;
                    Gizmos.DrawLine(rayStart, rayStart + Vector2.right * wallCheckDistance);
                }
                
                if (isCollidingWithWall)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireSphere(transform.position, 0.3f);
                }
            }
        }
    }
}
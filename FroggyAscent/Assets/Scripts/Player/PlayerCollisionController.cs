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
    
    [Header("Physics Materials")]
    public PhysicsMaterial2D bounceMat;
    public PhysicsMaterial2D normalMat;
    public PhysicsMaterial2D slopeMat;
    
    [Header("Slope Settings")]
    public float slopeThreshold = 0.95f;
    public float slopeSlideForce = 10f;
    public float minBounce = 0.1f;
    public float maxBounce = 1.0f;
    
    [Header("Material Swap Settings")]
    public float predictiveRaycastDistance = 0.3f;
    public float materialSwapVelocityThreshold = -2f;
    public float wallDetectionThreshold = 0.7f;
    
    private bool isGrounded;
    private bool isOnIce;
    private bool onSlope;
    private bool isJumping;
    private bool isCollidingWithWall;
    
    private Collider2D playerCollider;
    private Rigidbody2D rb;
    private PlayerAnimationController animationController;
    private PlayerJumpController jumpController;
    private PlayerMovementController movementController;
    private PlayerIcePhysicsController icePhysicsController;
    
    private RaycastHit2D[] groundHits;
    private ContactPoint2D[] contactPoints = new ContactPoint2D[8];
    private int contactCount;
    
    private void Awake()
    {
        playerCollider = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();
        animationController = GetComponent<PlayerAnimationController>();
        jumpController = GetComponent<PlayerJumpController>();
        movementController = GetComponent<PlayerMovementController>();
        icePhysicsController = GetComponent<PlayerIcePhysicsController>();
        
        groundHits = new RaycastHit2D[numberOfRays];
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
    
    private void FixedUpdate()
    {
        PredictiveGroundCheck();
    }
    
    private void PredictiveGroundCheck()
    {
        if (rb.velocity.y < materialSwapVelocityThreshold)
        {
            Vector2 velocityDir = rb.velocity.normalized;
            float checkDistance = predictiveRaycastDistance + (Mathf.Abs(rb.velocity.y) * 0.05f);
            
            RaycastHit2D predictHit = Physics2D.Raycast(
                transform.position, 
                Vector2.down, 
                checkDistance, 
                groundLayer
            );
            
            if (predictHit.collider != null)
            {
                float upDot = Vector2.Dot(predictHit.normal, Vector2.up);
                if (upDot > wallDetectionThreshold)
                {
                    SwitchToNormalMaterial();
                }
                else
                {
                    SwitchToBounceMaterial();
                }
            }
        }
    }
    
    public void CheckGrounded()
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
        
        isCollidingWithWall = DetectWallCollision();
        
        bool groundBelow = CheckGroundBelow();
        
        animationController.SetGrounded(isGrounded);
        
        if (isGrounded && !jumpController.IsChargingJump())
        {
            animationController.ResetCancelJumpChargeTrigger();
        }
        
        if (isGrounded && onSlope && jumpController.IsChargingJump())
        {
            jumpController.CancelJumpCharge();
        }
        
        if (rb.velocity.y < 0)
        {
            if (groundBelow || isGrounded)
            {
                if (!isCollidingWithWall)
                {
                    SwitchToNormalMaterial();
                }
                return;
            }
            else if (!isGrounded && isJumping)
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
            
            SwitchToNormalMaterial();
            animationController.SetHit(false);
            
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
            groundHits[i] = hit;
            
            if (hit.collider != null)
            {
                float upwardDotProduct = Vector2.Dot(hit.normal, Vector2.up);
                if (upwardDotProduct > wallDetectionThreshold)
                {
                    foundGround = true;
                }
            }
        }
        
        return foundGround;
    }
    
    private bool DetectWallCollision()
    {
        if (playerCollider != null)
        {
            contactCount = playerCollider.GetContacts(contactPoints);
            
            for (int i = 0; i < contactCount; i++)
            {
                float upDot = Vector2.Dot(contactPoints[i].normal, Vector2.up);
                
                if (Mathf.Abs(upDot) < wallDetectionThreshold)
                {
                    return true;
                }
            }
        }
        
        return false;
    }
    
    public void SwitchToNormalMaterial()
    {
        if (isOnIce) return;
        
        if (jumpController.IsJumping() && !isGrounded && rb.velocity.y > 0) return;
        
        if (normalMat != null && playerCollider.sharedMaterial != normalMat)
        {
            playerCollider.sharedMaterial = normalMat;
            Debug.Log("Switched to normal material");
        }
    }
    
    public void SwitchToBounceMaterial()
    {
        if (isOnIce) return;
        
        if (bounceMat != null && playerCollider.sharedMaterial != bounceMat)
        {
            playerCollider.sharedMaterial = bounceMat;
            Debug.Log("Switched to bounce material");
        }
    }
    
    public void SwitchToSlopeMaterial()
    {
        if (slopeMat != null && playerCollider.sharedMaterial != slopeMat)
        {
            playerCollider.sharedMaterial = slopeMat;
            Debug.Log("Switched to slope material");
        }
    }
    
    public void ApplyBounceMaterial(float bounciness)
    {
        if (isOnIce) return;
        
        if (bounceMat != null)
        {
            bounceMat.bounciness = bounciness;
            playerCollider.sharedMaterial = bounceMat;
            Debug.Log("Applied bounce material with bounciness: " + bounciness);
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
        
        animationController.SetHit(true);
        animationController.SetWalking(false);

        bool isWallCollision = false;
        bool isGroundCollision = false;
        
        Debug.Log("Collision Velocity: " + rb.velocity + " Contact Count: " + collision.contactCount);
        
        foreach (ContactPoint2D contact in collision.contacts)
        {
            float upDot = Vector2.Dot(contact.normal, Vector2.up);
            Debug.Log("Contact normal: " + contact.normal + " UpDot: " + upDot);
            
            if (upDot < wallDetectionThreshold)
            {
                isWallCollision = true;
            }
            
            if (upDot > wallDetectionThreshold)
            {
                isGroundCollision = true;
            }
        }
        
        Debug.Log("isWallCollision: " + isWallCollision + " isGroundCollision: " + isGroundCollision);
        
        float velocityMagnitude = rb.velocity.magnitude;
        bool hasSignificantVelocity = velocityMagnitude > 5f;
        
        if (((1 << collision.gameObject.layer) & groundLayer) != 0)
        {
            if (isWallCollision && !isGroundCollision)
            {
                SwitchToBounceMaterial();
                Debug.Log("Wall collision - applying bounce material");
                return;
            }
            
            if (isGroundCollision && !isWallCollision && !isOnIce && playerCollider.sharedMaterial != bounceMat)
            {
                SwitchToNormalMaterial();
                animationController.SetHit(false);
                Debug.Log("Ground collision - applying normal material");
                return;
            }
            
            if (isWallCollision && isGroundCollision)
            {
                if (hasSignificantVelocity)
                {
                    SwitchToBounceMaterial();
                    Debug.Log("Corner collision with high velocity - applying bounce material");
                }
                else
                {
                    SwitchToNormalMaterial();
                    animationController.SetHit(false);
                    Debug.Log("Corner collision with low velocity - applying normal material");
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
        
        Debug.Log("Collision Exit - Current Velocity: " + rb.velocity);
    }
    
    public bool IsGrounded() { return isGrounded; }
    public bool IsOnSlope() { return onSlope; }
    public bool IsOnIce() { return isOnIce; }
    public bool IsCollidingWithWall() { return isCollidingWithWall; }
    
    public void SetOnIce(bool onIce) { isOnIce = onIce; }
    public void SetJumping(bool jumping) { isJumping = jumping; }
    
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
            Vector2 center = transform.position;
            
            for (int i = 0; i < numberOfRays; i++)
            {
                float xOffset = (((float)i / (numberOfRays - 1)) - 0.5f) * raySpread * width;
                Vector2 rayStart = center + new Vector2(xOffset, 0);
                
                bool hitDetected = false;
                Vector2 hitPoint = Vector2.zero;
                
                if (groundHits != null && i < groundHits.Length && groundHits[i].collider != null)
                {
                    hitDetected = true;
                    hitPoint = groundHits[i].point;
                }
                else
                {
                    RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down, rayLength, groundLayer);
                    hitDetected = hit.collider != null;
                    if (hitDetected) hitPoint = hit.point;
                }
                
                Gizmos.color = hitDetected ? Color.green : Color.red;
                Gizmos.DrawLine(rayStart, rayStart + Vector2.down * rayLength);
                
                if (hitDetected)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawWireSphere(hitPoint, 0.1f);
                }
            }
            
            if (rb != null && rb.velocity.y < 0)
            {
                Gizmos.color = Color.cyan;
                Vector2 predictiveStart = transform.position;
                float checkDistance = predictiveRaycastDistance + (Mathf.Abs(rb.velocity.y) * 0.05f);
                Gizmos.DrawLine(predictiveStart, predictiveStart + Vector2.down * checkDistance);
            }
            
            if (isCollidingWithWall)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, 0.5f);
            }
        }
    }
}
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlayerCollisionController : MonoBehaviour
{
    [Header("Ground Detection")]
    public float rayLength = 2f;
    public int numberOfRays = 3;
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
    
    private bool isGrounded;
    private bool isOnIce;
    private bool onSlope;
    private bool isJumping;
    
    private Collider2D playerCollider;
    private Rigidbody2D rb;
    private Animator animator;
    private PlayerJumpController jumpController;
    private PlayerMovementController movementController;
    
    private static readonly string ANIM_GROUNDED = "Grounded";
    private static readonly string ANIM_HIT = "Hit";
    private static readonly string ANIM_JUMP = "Jump";
    private static readonly string ANIM_JUMP_START = "JumpStart";
    private static readonly string ANIM_IS_WALKING = "IsWalking";
    
    private void Awake()
    {
        playerCollider = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        jumpController = GetComponent<PlayerJumpController>();
        movementController = GetComponent<PlayerMovementController>();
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
        
        animator.SetBool(ANIM_GROUNDED, isGrounded);
        
        if (isGrounded && !jumpController.IsChargingJump())
        {
            animator.ResetTrigger("CancelJumpCharge");
        }
        
        if (isGrounded && onSlope && jumpController.IsChargingJump())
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
            animator.SetBool(ANIM_HIT, false);
            
            if (bounceMat != null)
                bounceMat.bounciness = minBounce;
        }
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
                    SwitchToNormalMaterial();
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
    
    public void SetOnIce(bool onIce) { isOnIce = onIce; }
    public void SetJumping(bool jumping) { isJumping = jumping; }
    

    private void OnCollisionEnter2D(Collision2D collision)
    {

        if (collision.gameObject.CompareTag("Slippery"))
        {
            isOnIce = true;
            movementController.SetOnIce(true);
        }
        
        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            transform.parent = collision.transform;
        }
        
        // Cancel jump charge on slope collision
        if (collision.gameObject.CompareTag("Slope"))
        {
            jumpController.CancelJumpCharge();
        }
        

        animator.SetBool(ANIM_HIT, true);
        animator.SetBool(ANIM_IS_WALKING, false);

        if (((1 << collision.gameObject.layer) & groundLayer) != 0 && !isOnIce && playerCollider.sharedMaterial != bounceMat)
        {
            SwitchToNormalMaterial();
            animator.SetBool(ANIM_HIT, false);
            return;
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
            
            animator.ResetTrigger(ANIM_JUMP_START);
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
        }
        
        if (collision.gameObject.CompareTag("Slope"))
        {
            onSlope = false;
            movementController.SetOnSlope(false);
        }
        
        jumpController.CancelJumpCharge();
    }
    
    private void OnDrawGizmos()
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
}
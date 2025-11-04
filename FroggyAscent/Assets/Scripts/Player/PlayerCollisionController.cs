using System.Collections;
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
    private bool shouldDetachFromParent = false;
    public bool isExiting = false;

    private Collider2D playerCollider;
    private Rigidbody2D rb;
    private PlayerAnimationController animationController;
    private PlayerJumpController jumpController;
    private PlayerMovementController movementController;
    private PlayerIcePhysicsController icePhysicsController;

    private bool wasHit = false;
    private bool pendingLandSfx = false;

    public float playerNormLandVol = 0.2f;
    public float playerHardLandVol = 0.1f;

    private void Awake()
    {
        playerCollider = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();
        animationController = FindObjectOfType<PlayerAnimationController>();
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

        wasHit = false;

    }

    private void Update()
    {
        CheckWallCollision();

        if (shouldDetachFromParent && !isExiting)
        {
            transform.parent = null;
            shouldDetachFromParent = false;
        }
    }

    public void CheckGrounded()
    {
        bool wasGrounded = isGrounded;

        Vector2 boxCenter = (Vector2)transform.position + groundCheckBoxOffset;
        Vector2 boxLeft = boxCenter - new Vector2(groundCheckBoxSize.x / 2, 0);
        Vector2 boxRight = boxCenter + new Vector2(groundCheckBoxSize.x / 2, 0);

        float dynamicDistance = 0.15f;
        float maxGroundCheckDistance = 0.35f;

        if (rb.velocity.y < -1f)
        {
            dynamicDistance = Mathf.Min(0.15f + (Mathf.Abs(rb.velocity.y) * 0.02f), maxGroundCheckDistance);
        }

        RaycastHit2D hitCenter = Physics2D.CircleCast(boxCenter, groundDetectionRadius, Vector2.down, dynamicDistance, groundLayer);
        RaycastHit2D hitLeft = Physics2D.CircleCast(boxLeft, groundDetectionRadius, Vector2.down, dynamicDistance, groundLayer);
        RaycastHit2D hitRight = Physics2D.CircleCast(boxRight, groundDetectionRadius, Vector2.down, dynamicDistance, groundLayer);

        bool validGroundFound = false;
        bool slopeFound = false;

        if (hitCenter.collider != null)
        {
            if (hitCenter.collider.CompareTag("Slope"))
            {
                slopeFound = true;
            }
            else
            {
                float upDot = Vector2.Dot(hitCenter.normal, Vector2.up);
                if (upDot > 0.7f) validGroundFound = true;
            }
        }

        if (!validGroundFound && hitLeft.collider != null)
        {
            if (hitLeft.collider.CompareTag("Slope"))
            {
                slopeFound = true;
            }
            else
            {
                float upDot = Vector2.Dot(hitLeft.normal, Vector2.up);
                if (upDot > 0.7f) validGroundFound = true;
            }
        }

        if (!validGroundFound && hitRight.collider != null)
        {
            if (hitRight.collider.CompareTag("Slope"))
            {
                slopeFound = true;
            }
            else
            {
                float upDot = Vector2.Dot(hitRight.normal, Vector2.up);
                if (upDot > 0.7f) validGroundFound = true;
            }
        }

        if (validGroundFound)
        {
            isGrounded = true;
            onSlope = false;
        }
        else if (slopeFound)
        {
            isGrounded = false;
            onSlope = true;
            SwitchToSlopeMaterial();
        }
        else
        {
            isGrounded = false;
            onSlope = false;
        }

        // Handle ice physics ground detection
        if (icePhysicsController.IsOnIce() && wasGrounded)
        {
            if (!isGrounded && Mathf.Abs(rb.velocity.y) < 0.2f)
            {
                float iceCheckDistance = 0.2f;
                RaycastHit2D iceCheck = Physics2D.CircleCast(transform.position, groundDetectionRadius, Vector2.down, iceCheckDistance);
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

        // Check ground below for material switching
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

        // Handle wall collisions
        if (isCollidingWithWall && !isGrounded)
        {
            bool movingIntoWall = (collidingLeft && rb.velocity.x < -0.5f) || 
                                 (collidingRight && rb.velocity.x > 0.5f);

            if (movingIntoWall && Mathf.Abs(rb.velocity.x) > 2f)
            {
                SwitchToBounceMaterial();
                animationController.SetHit(true);
            }
        }

        // Update states for other components
        jumpController.SetGroundedState(isGrounded);
        movementController.SetGroundedState(isGrounded);
        movementController.SetOnSlope(onSlope);

        // Handle landing
        if (isGrounded && !wasGrounded && !isOnIce)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            isJumping = false;

            if (jumpController.IsChargingJump())
            {
                jumpController.CancelJumpCharge();
            }

            if (!isCollidingWithWall)
            {
                SwitchToNormalMaterial();
            }

            if (wasHit || pendingLandSfx)
            {
                AudioManager.Instance.PlaySFXPitch("playerLand", playerHardLandVol, 0.9f, 1.1f);
                Debug.Log("Player hard land audio played");
                wasHit = false;
                pendingLandSfx = false;
            }
            else if (!isOnIce)
            {
                AudioManager.Instance.PlaySFXPitch("playerNormLand", playerNormLandVol,0.95f,1.05f);
                Debug.Log("Player normal land audio played");
            }
            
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
        float dynamicRayLength = rayLength;
        float maxRayLength = rayLength * 1.5f;

        if (rb.velocity.y < -1f)
        {
            dynamicRayLength = Mathf.Min(rayLength + (Mathf.Abs(rb.velocity.y) * 0.05f), maxRayLength);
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

        // Use predictive ray for fast-falling objects
        if (!foundGround && rb.velocity.y < -1f)
        {
            Vector2 predictiveRayStart = center;
            float predictiveLength = Mathf.Min(dynamicRayLength + (Mathf.Abs(rb.velocity.y) * 0.1f), maxRayLength * 1.2f);
            float predictiveRadius = groundDetectionRadius * (1.0f + (Mathf.Abs(rb.velocity.y) * 0.05f));
            predictiveRadius = Mathf.Min(predictiveRadius, groundDetectionRadius * 1.5f);

            RaycastHit2D predictiveHit = Physics2D.CircleCast(predictiveRayStart, predictiveRadius, Vector2.down, predictiveLength, groundLayer);

            if (predictiveHit.collider != null)
            {
                float upDot = Vector2.Dot(predictiveHit.normal, Vector2.up);
                if (upDot > 0.7f)
                {
                    float distance = predictiveHit.distance;
                    if (distance < rayLength * 1.2f)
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
        bool slopeDetectedInWallCheck = false;

        float height = playerCollider.bounds.size.y;
        Vector2 center = transform.position;

        // Left wall check
        for (int i = 0; i < wallRayCount; i++)
        {
            float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
            Vector2 rayStart = center + new Vector2(0, yOffset);
            RaycastHit2D hit = Physics2D.CircleCast(rayStart, groundDetectionRadius, Vector2.left, wallCheckDistance, groundLayer);

            Debug.DrawRay(rayStart, Vector2.left * wallCheckDistance, hit.collider ? Color.red : Color.yellow);

            if (hit.collider != null)
            {
                if (hit.collider.CompareTag("Slope"))
                {
                    slopeDetectedInWallCheck = true;
                    onSlope = true;
                    movementController.SetOnSlope(true);
                    SwitchToSlopeMaterial();
                }

                collidingLeft = true;
                break;
            }
        }

        // Right wall check
        for (int i = 0; i < wallRayCount; i++)
        {
            float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
            Vector2 rayStart = center + new Vector2(0, yOffset);
            RaycastHit2D hit = Physics2D.CircleCast(rayStart, groundDetectionRadius, Vector2.right, wallCheckDistance, groundLayer);

            Debug.DrawRay(rayStart, Vector2.right * wallCheckDistance, hit.collider ? Color.red : Color.yellow);

            if (hit.collider != null)
            {
                if (hit.collider.CompareTag("Slope"))
                {
                    slopeDetectedInWallCheck = true;
                    onSlope = true;
                    movementController.SetOnSlope(true);
                    SwitchToSlopeMaterial();
                }

                collidingRight = true;
                break;
            }
        }

        bool wasCollidingWithWall = isCollidingWithWall;
        isCollidingWithWall = collidingLeft || collidingRight;

        if (slopeDetectedInWallCheck)
        {
            return;
        }

        // Handle new wall collisions
        if (!wasCollidingWithWall && isCollidingWithWall && !isGrounded)
        {
            if (!onSlope)
            {
                animationController.SetHit(true);
                wasHit = true;
                pendingLandSfx = true;
            }
        }

        // Handle bounce on walls when moving fast
        if (isCollidingWithWall && !isGrounded && !onSlope)
        {
            bool movingIntoWall = (collidingLeft && rb.velocity.x < -1f) || (collidingRight && rb.velocity.x > 1f);

            if (movingIntoWall && Mathf.Abs(rb.velocity.x) > 2f)
            {
                SwitchToBounceMaterial();
                animationController.SetHit(true);
            }
        }
    }

    public void SwitchToNormalMaterial()
    {
        if (isOnIce) return;

        if (normalMat != null && playerCollider.sharedMaterial != normalMat)
        {
            playerCollider.sharedMaterial = normalMat;
        }
    }

    public void SwitchToBounceMaterial()
    {
        if (isOnIce) return;
        if (onSlope) return;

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
        if (onSlope) return;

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
            SwitchToSlopeMaterial();
        }

        if (!isGrounded)
        {
            animationController.SetHit(true);
                    wasHit = true;
        
            if (rb.velocity.y < 0)
            {
                pendingLandSfx = true;
            }
            AudioManager.Instance.PlaySFXPitch("playerHit", playerHardLandVol, 0.9f,1.1f);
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

        if (((1 << collision.gameObject.layer) & groundLayer) != 0 &&
            !isGrounded && jumpController.IsJumping())
        {
            if (isCollidingWithWall)
            {
                animationController.SetHit(true);
                SwitchToBounceMaterial();
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            shouldDetachFromParent = true;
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

        if (!isGrounded)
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

            // Ground check rays
            for (int i = 0; i < numberOfRays; i++)
            {
                float xOffset = (((float)i / (numberOfRays - 1)) - 0.5f) * raySpread * width;
                Vector2 rayStart = center + new Vector2(xOffset, 0);

                Gizmos.color = Color.red;
                Gizmos.DrawLine(rayStart, rayStart + Vector2.down * dynamicRayLength);

                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(rayStart + Vector2.down * dynamicRayLength, dynamicDetectionRadius);
            }

            // Wall check rays
            if (Application.isPlaying)
            {
                // Left rays
                for (int i = 0; i < wallRayCount; i++)
                {
                    float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
                    Vector2 rayStart = center + new Vector2(0, yOffset);

                    Gizmos.color = collidingLeft ? Color.red : Color.yellow;
                    Gizmos.DrawLine(rayStart, rayStart + Vector2.left * wallCheckDistance);
                    Gizmos.DrawWireSphere(rayStart + Vector2.left * wallCheckDistance, groundDetectionRadius);
                }

                // Right rays
                for (int i = 0; i < wallRayCount; i++)
                {
                    float yOffset = (((float)i / (wallRayCount - 1)) - 0.5f) * wallRaySpacing * height;
                    Vector2 rayStart = center + new Vector2(0, yOffset);

                    Gizmos.color = collidingRight ? Color.red : Color.yellow;
                    Gizmos.DrawLine(rayStart, rayStart + Vector2.right * wallCheckDistance);
                    Gizmos.DrawWireSphere(rayStart + Vector2.right * wallCheckDistance, groundDetectionRadius);
                }

                if (isCollidingWithWall)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireSphere(transform.position, 0.3f);
                }

                // Predictive ray for fast-falling
                Vector2 predictiveRayStart = center;
                float predictiveLength = dynamicRayLength + (Mathf.Abs(rb.velocity.y) * 0.15f);

                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(predictiveRayStart, predictiveRayStart + Vector2.down * predictiveLength);
                Gizmos.DrawWireSphere(predictiveRayStart + Vector2.down * predictiveLength, dynamicDetectionRadius * 1.5f);
            }
        }
    }

    private void OnApplicationQuit()
    {
        isExiting = true;
        transform.parent = null;
    }
}
using UnityEngine;

public class GrappleSwingController : MonoBehaviour
{
    [Header("Swing Settings")]
    public float swingForce = 12f;
    public float maxSwingSpeed = 15f;
    public float upwardBoost = 0.3f;
    public bool useRawInput = false;
    
    [Header("Swing Arc Control")]
    public float aboveAttachmentDamping = 0.8f;
    public float highAngleDamping = 0.6f;
    public float maxVerticalAngleThreshold = 65f;
    public float naturalArcBias = 0.3f;
    
    [Header("Release Settings")]
    public float releaseMultiplier = 1.5f;
    public float upwardReleaseBoost = 5f;
    public float maxReleaseVelocity = 25f;

    private Rigidbody2D rb;
    private PlayerGrappleController grappleController;
    private GrapplingGun grapplingGun;
    private PlayerMovementController movementController;
    
    private bool isSwinging = false;
    private bool wasSwinging = false;
    private Vector2 lastSwingVelocity;
    private Vector2 lastGrapplePoint;
    private Vector2 lastGrappleDirection;
    private float swingDuration = 0f;
    private bool isAttachedToWall = false;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        grappleController = GetComponent<PlayerGrappleController>();
        movementController = GetComponent<PlayerMovementController>();
        grapplingGun = grappleController.grapplingGun;
    }

    private void Update()
    {
        bool isGrappling = grappleController.GetCurrentState() == PlayerGrappleController.GrappleState.Connected ||
                           grappleController.GetCurrentState() == PlayerGrappleController.GrappleState.Pulling;
        
        // Check previous and current swing state
        wasSwinging = isSwinging;
        isSwinging = isGrappling && grapplingGun && grapplingGun.m_springJoint2D && grapplingGun.m_springJoint2D.enabled;
        
        // When first attaching, check if we're on a wall
        if (isSwinging && !wasSwinging)
        {
            CheckInitialWallAttachment();
        }
        
        // Track swing data while swinging
        if (isSwinging)
        {
            swingDuration += Time.deltaTime;
            lastSwingVelocity = rb.velocity;
            lastGrapplePoint = grapplingGun.grapplePoint;
            lastGrappleDirection = (lastGrapplePoint - (Vector2)transform.position).normalized;
        }
        else
        {
            swingDuration = 0f;
        }
        
        // Handle swing release
        if (wasSwinging && !isSwinging)
        {
            if (isAttachedToWall)
            {
                // Just preserve momentum when detaching from walls
                rb.velocity = lastSwingVelocity;
            }
            else if (IsActuallySwinging())
            {
                // Apply consistent predictable boost on release
                ApplyReleaseBoost();
            }
            else
            {
                // Not enough momentum - just preserve what we have
                rb.velocity = lastSwingVelocity;
            }
        }
    }
    
    private void CheckInitialWallAttachment()
    {
        Vector2 grappleDirection = (grapplingGun.grapplePoint - (Vector2)transform.position).normalized;
        
        RaycastHit2D hit = Physics2D.Raycast(transform.position, grappleDirection, 
            Vector2.Distance(transform.position, grapplingGun.grapplePoint) * 0.9f);
        
        if (hit.collider != null)
        {
            Vector2 surfaceNormal = hit.normal;
            bool isVerticalWall = Mathf.Abs(surfaceNormal.x) > 0.7f;
            bool isBottomOfPlatform = surfaceNormal.y < -0.7f;
            
            isAttachedToWall = isVerticalWall && !isBottomOfPlatform;
        }
        else
        {
            isAttachedToWall = false;
        }
    }
    
    private bool IsActuallySwinging()
    {
        if (isAttachedToWall)
        {
            return false;
        }
        
        // Check if we're in a true swinging motion
        Vector2 normalizedVelocity = lastSwingVelocity.normalized;
        Vector2 normalizedGrappleDir = lastGrappleDirection.normalized;
        float dotProduct = Vector2.Dot(normalizedVelocity, normalizedGrappleDir);
        
        // Arc movement check
        bool hasArcMovement = Mathf.Abs(dotProduct) < 0.85f && lastSwingVelocity.magnitude > 3f;
        
        // Pendulum swing check
        bool grappleAbovePlayer = lastGrapplePoint.y > transform.position.y + 0.5f;
        bool hasHorizontalVelocity = Mathf.Abs(lastSwingVelocity.x) > 2f;
        bool isPendulumSwing = grappleAbovePlayer && hasHorizontalVelocity;
        
        // Additional checks
        bool grappleBelowPlayer = lastGrapplePoint.y < transform.position.y - 0.5f;
        bool hasMeaningfulSwingDuration = swingDuration > 0.2f;
        bool hasSignificantVelocity = lastSwingVelocity.magnitude > 3f;
        
        return hasArcMovement || grappleBelowPlayer || isPendulumSwing || 
              hasMeaningfulSwingDuration || hasSignificantVelocity;
    }
    
    private void FixedUpdate()
    {
        if (isSwinging)
        {
            ApplySwingMomentum();
        }
    }
    
    private void ApplyReleaseBoost()
    {
        if (isAttachedToWall)
        {
            rb.velocity = lastSwingVelocity;
            return;
        }
        
        Vector2 releaseVelocity = lastSwingVelocity;
        Vector2 ropeDirection = ((Vector2)transform.position - lastGrapplePoint).normalized;
        Vector2 tangentialDir = new Vector2(-ropeDirection.y, ropeDirection.x);
        
        // Get the tangential component of our velocity
        Vector2 tangentialVelocity = Vector2.Dot(releaseVelocity, tangentialDir) * tangentialDir;
        
        // Create a boosted velocity from the tangential component
        Vector2 boostedVelocity = tangentialVelocity * releaseMultiplier;
        
        // Add a bit of the original velocity for smoother transitions
        boostedVelocity += releaseVelocity * 0.25f;
        
        // Add a consistent upward boost
        boostedVelocity += Vector2.up * upwardReleaseBoost;
        
        // Apply the clamped velocity
        rb.velocity = ClampVelocity(boostedVelocity);
    }
    
    private Vector2 ClampVelocity(Vector2 velocity)
    {
        if (velocity.magnitude > maxReleaseVelocity)
        {
            return velocity.normalized * maxReleaseVelocity;
        }
        return velocity;
    }
    
    private void ApplySwingMomentum()
    {
        // Get current input
        float horizontalInput;
        if (useRawInput) {
            horizontalInput = Input.GetAxisRaw("Horizontal");
        } else {
            horizontalInput = movementController != null ? 
                movementController.GetHorizontalInput() : 
                Input.GetAxisRaw("Horizontal");
        }
            
        // Apply passive swing if no input
        if (Mathf.Abs(horizontalInput) < 0.1f)
        {
            ApplyNaturalArcMotion();
            return;
        }
        
        // Calculate swing direction
        Vector2 vectorToGrapplePoint = grapplingGun.grapplePoint - (Vector2)transform.position;
        float distanceToGrapplePoint = vectorToGrapplePoint.magnitude;
        Vector2 dirToGrapplePoint = vectorToGrapplePoint / distanceToGrapplePoint;
        
        float swingAngle = Mathf.Atan2(vectorToGrapplePoint.y, vectorToGrapplePoint.x) * Mathf.Rad2Deg;
        
        // Calculate perpendicular direction based on input
        Vector2 perpendicularDir;
        if (horizontalInput < 0)
        {
            perpendicularDir = new Vector2(-dirToGrapplePoint.y, dirToGrapplePoint.x);
        }
        else
        {
            perpendicularDir = new Vector2(dirToGrapplePoint.y, -dirToGrapplePoint.x);
        }
        
        // Calculate current swing velocity components
        Vector2 radialVelocity = Vector2.Dot(rb.velocity, dirToGrapplePoint) * dirToGrapplePoint;
        Vector2 tangentialVelocity = rb.velocity - radialVelocity;
        float tangentialSpeed = tangentialVelocity.magnitude;
        
        // Calculate position-based multipliers
        float heightRatio = (transform.position.y - grapplingGun.grapplePoint.y) / distanceToGrapplePoint;
        bool isAboveAttachment = transform.position.y > grapplingGun.grapplePoint.y;
        float heightMultiplier = Mathf.Clamp01(1.0f - heightRatio);
        
        // Apply angle-based damping for more predictable control
        float absoluteVerticalAngle = Mathf.Abs(90f - Mathf.Abs(swingAngle));
        float angleDampingFactor = 1.0f;
        
        if (absoluteVerticalAngle > maxVerticalAngleThreshold)
        {
            float angleRatio = (absoluteVerticalAngle - maxVerticalAngleThreshold) / 
                              (90f - maxVerticalAngleThreshold);
            angleDampingFactor = Mathf.Lerp(1.0f, highAngleDamping, angleRatio);
        }

        // Apply damping when above attachment point
        float attachmentDampingFactor = isAboveAttachment ? aboveAttachmentDamping : 1.0f;
        
        // Scale force based on current speed to prevent excessive acceleration
        float speedRatio = Mathf.Clamp01(tangentialSpeed / maxSwingSpeed);
        
        // Calculate final force to apply
        float adjustedForce = swingForce * (1f - speedRatio) * heightMultiplier * 
                             angleDampingFactor * attachmentDampingFactor;

        // Calculate upward boost based on rope angle
        float upwardFactor = Mathf.Clamp01(1.0f - absoluteVerticalAngle / 90f);
        Vector2 upwardForce = Vector2.up * adjustedForce * upwardBoost * upwardFactor;
        
        // Add natural pendulum influence for more realistic feel
        Vector2 pendulumInfluence = CalculatePendulumDirection() * adjustedForce * naturalArcBias;
        
        // Apply forces
        rb.AddForce(perpendicularDir * adjustedForce, ForceMode2D.Force);
        rb.AddForce(upwardForce, ForceMode2D.Force);
        rb.AddForce(pendulumInfluence, ForceMode2D.Force);
    }
    
    private void ApplyNaturalArcMotion()
    {
        // Apply a gentle pendulum force when not actively controlling
        Vector2 pendulumDir = CalculatePendulumDirection();
        float naturalForce = swingForce * 0.15f;
        rb.AddForce(pendulumDir * naturalForce, ForceMode2D.Force);
    }
    
    private Vector2 CalculatePendulumDirection()
    {
        // Calculate the direction a pendulum would naturally swing (perpendicular to rope, aligned with gravity)
        Vector2 toAttachment = grapplingGun.grapplePoint - (Vector2)transform.position;
        Vector2 gravityDirection = Physics2D.gravity.normalized;
        Vector2 normalToRope = new Vector2(-toAttachment.y, toAttachment.x).normalized;
        
        if (Vector2.Dot(normalToRope, gravityDirection) > 0)
        {
            normalToRope = -normalToRope;
        }
        
        return normalToRope;
    }
}
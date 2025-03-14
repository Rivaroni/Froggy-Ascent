using UnityEngine;

public class GrappleSwingController : MonoBehaviour
{
    [Header("Swing Momentum Settings")]
    public float swingForce = 12f;
    public float maxSwingSpeed = 15f;
    public float arcMultiplier = 0.2f;
    public float upwardBoost = 0.3f;
    public bool useRawInput = false;

    [Header("Swing Arc Control")]
    public float aboveAttachmentDamping = 0.8f;
    public float highAngleDamping = 0.6f;
    public float maxVerticalAngleThreshold = 65f;
    public float naturalArcBias = 0.3f;
    
    [Header("Release Boost Settings")]
    public float releaseBoostMultiplier = 1.7f;
    public float minUpwardReleaseBoost = 2f;
    public float maxUpwardReleaseBoost = 8f;
    public float maxReleaseVelocity = 25f;
    public bool apexBoostEnabled = true;
    public float passiveSwingMultiplier = 1.5f;
    public float standardBoostMultiplier = 1.5f;
    public float pendulumBoostMultiplier = 1.4f; 
    
    [Header("Apex Detection Settings")]
    public float verticalVelocityThreshold = 2.0f;
    public float apexTimingWindow = 0.1f;
    public float apexPrecisionThreshold = 0.5f;
    public float apexBoostAmount = 1.6f;
    
    [Header("Momentum Settings")]
    public float minMomentumThreshold = 3f;         
    public float maxMomentumThreshold = 20f;

    private Rigidbody2D rb;
    private PlayerGrappleController grappleController;
    private GrapplingGun grapplingGun;
    private PlayerMovementController movementController;
    
    private bool isSwinging = false;
    private Vector2 swingDirection = Vector2.zero;
    private bool hasAppliedInput = false;
    private float timeSinceLastInput = 0f;
    private float timeAtLowVerticalSpeed = 0f;
    
    private bool hasGivenApexBoost = false;
    private bool apexOpportunityPassed = false;
    private bool reachedVerticalApex = false;
    private float lowestVerticalVelocity = 1000f;
    private float lastVerticalVelocity = 0f;
    private float peakSwingMomentum = 0f;
    
    private bool wasSwinging = false;
    private Vector2 lastSwingVelocity;
    private bool wasAtApex = false;
    private bool wasNearApex = false;
    private Vector2 lastGrapplePoint;
    private Vector2 lastGrappleDirection;
    private float swingDuration = 0f;
    private float lastHorizontalInput = 0f;
    
    private bool isAttachedToWall = false;
    private bool justShotGrapple = true;
    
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
        
        // Only reset wall state when actually starting a new grapple sequence
        if (!isGrappling && grappleController.GetCurrentState() == PlayerGrappleController.GrappleState.Idle)
        {
            justShotGrapple = true;
            hasGivenApexBoost = false;
            apexOpportunityPassed = false;
            reachedVerticalApex = false;
            // Don't reset isAttachedToWall here!
        }
        
        float horizontalInput = useRawInput ? 
            Input.GetAxisRaw("Horizontal") : 
            (movementController != null ? movementController.GetHorizontalInput() : Input.GetAxisRaw("Horizontal"));
            
        if (Mathf.Abs(horizontalInput) > 0.1f)
        {
            hasAppliedInput = true;
            timeSinceLastInput = 0f;
            lastHorizontalInput = horizontalInput;
        }
        else if (hasAppliedInput)
        {
            timeSinceLastInput += Time.deltaTime;
        }
        
        wasSwinging = isSwinging;
        
        bool wasGrappling = isSwinging;
        isSwinging = isGrappling && grapplingGun && grapplingGun.m_springJoint2D && grapplingGun.m_springJoint2D.enabled;
        
        // Check for wall attachment only once at the start of a new grapple
        if (isSwinging && !wasGrappling && justShotGrapple)
        {
            justShotGrapple = false;
            CheckInitialWallAttachment();
            Debug.Log("[Grapple State] isAttachedToWall: " + isAttachedToWall);
        }
        
        if (isSwinging)
        {
            swingDuration += Time.deltaTime;
            
            float currentMomentum = rb.velocity.magnitude;
            if (currentMomentum > peakSwingMomentum)
            {
                peakSwingMomentum = currentMomentum;
            }
            
            // Only track apex data if not attached to a wall
            if (!isAttachedToWall)
            {
                float currentVerticalVelocity = Mathf.Abs(rb.velocity.y);
                
                bool isApproachingApex = currentVerticalVelocity < verticalVelocityThreshold && !reachedVerticalApex;
                bool isPastingApex = lastVerticalVelocity < currentVerticalVelocity && isApproachingApex;
                
                if (isApproachingApex)
                {
                    if (currentVerticalVelocity < lowestVerticalVelocity)
                    {
                        lowestVerticalVelocity = currentVerticalVelocity;
                        timeAtLowVerticalSpeed = 0f;
                    }
                    
                    timeAtLowVerticalSpeed += Time.deltaTime;
                    
                    if (lastVerticalVelocity < currentVerticalVelocity || timeAtLowVerticalSpeed >= apexTimingWindow)
                    {
                        reachedVerticalApex = true;
                        
                        wasAtApex = currentVerticalVelocity < apexPrecisionThreshold;
                        
                        wasNearApex = wasAtApex || currentVerticalVelocity < verticalVelocityThreshold * 0.8f;
                    }
                }
                else if (reachedVerticalApex && timeAtLowVerticalSpeed < apexTimingWindow)
                {
                    timeAtLowVerticalSpeed += Time.deltaTime;
                }
                else if (reachedVerticalApex && timeAtLowVerticalSpeed >= apexTimingWindow)
                {
                    apexOpportunityPassed = true;
                }
                
                lastVerticalVelocity = currentVerticalVelocity;
            }
            
            lastSwingVelocity = rb.velocity;
            lastGrapplePoint = grapplingGun.grapplePoint;
            lastGrappleDirection = (lastGrapplePoint - (Vector2)transform.position).normalized;
        }
        else
        {
            swingDuration = 0f;
            timeAtLowVerticalSpeed = 0f;
            lowestVerticalVelocity = 1000f;
            reachedVerticalApex = false;
            apexOpportunityPassed = false;
        }
        
        if (wasSwinging && !isSwinging)
        {
            // Make isAttachedToWall check the very first condition
            if (isAttachedToWall)
            {
                Debug.Log("[Grapple Release] Wall grapple detected - preserving existing momentum");
                rb.velocity = lastSwingVelocity;
            }
            else if (IsActuallySwinging())
            {
                Debug.Log("[Grapple Release] Applying swing boost");
                ApplyReleaseBoost();
            }
            else
            {
                Debug.Log("[Grapple Release] Not enough swing momentum - preserving existing momentum");
                rb.velocity = lastSwingVelocity;
            }
            
            hasAppliedInput = false;
            timeSinceLastInput = 0f;
            peakSwingMomentum = 0f;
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
            
            if (isVerticalWall && !isBottomOfPlatform)
            {
                Debug.Log("[Wall Detection] Vertical wall detected at start of grapple - disabling apex boost");
                isAttachedToWall = true;
                
                // Make sure all boost-related flags are properly set
                hasGivenApexBoost = true;
                apexOpportunityPassed = true;
                reachedVerticalApex = true;
                wasAtApex = false;
                wasNearApex = false;
            }
            else
            {
                // Explicitly set wall attachment to false for non-wall surfaces
                isAttachedToWall = false;
            }
        }
        else
        {
            // Explicitly set wall attachment to false if no collision detected
            isAttachedToWall = false;
        }
    }
    
    private bool IsActuallySwinging()
    {
        // First check - if attached to wall, not swinging
        if (isAttachedToWall)
        {
            return false;
        }
        
        Vector2 normalizedVelocity = lastSwingVelocity.normalized;
        Vector2 normalizedGrappleDir = lastGrappleDirection.normalized;
        float dotProduct = Vector2.Dot(normalizedVelocity, normalizedGrappleDir);
        
        bool hasArcMovement = Mathf.Abs(dotProduct) < 0.85f && lastSwingVelocity.magnitude > 3f;
        
        bool grappleAbovePlayer = lastGrapplePoint.y > transform.position.y + 0.5f;
        bool hasHorizontalVelocity = Mathf.Abs(lastSwingVelocity.x) > 2f;
        bool isPendulumSwing = grappleAbovePlayer && hasHorizontalVelocity;
        
        bool grappleBelowPlayer = lastGrapplePoint.y < transform.position.y - 0.5f;
        
        bool hasMeaningfulSwingDuration = swingDuration > 0.2f;
        
        bool hasSignificantVelocity = lastSwingVelocity.magnitude > 3f;
        
        bool isSwinging = hasArcMovement || grappleBelowPlayer || isPendulumSwing || 
                        hasMeaningfulSwingDuration || hasSignificantVelocity;

        return isSwinging;
    }
    
    private void FixedUpdate()
    {
        if (isSwinging)
        {
            ApplySwingMomentum();
        }
    }
    
    private float CalculateUpwardBoostAmount()
    {
        float momentumRatio = Mathf.InverseLerp(minMomentumThreshold, maxMomentumThreshold, peakSwingMomentum);
        
        return Mathf.Lerp(minUpwardReleaseBoost, maxUpwardReleaseBoost, momentumRatio);
    }
    
    private void ApplyReleaseBoost()
    {
        // Double-check wall attachment status for safety
        if (isAttachedToWall)
        {
            Debug.Log("[Wall Release] Vertical wall detected - preserving momentum only");
            rb.velocity = lastSwingVelocity;
            return;
        }
        
        Vector2 releaseVelocity = lastSwingVelocity;
        Vector2 boostedVelocity;
        
        Vector2 ropeDirection = ((Vector2)transform.position - lastGrapplePoint).normalized;
        Vector2 tangentialDir = new Vector2(-ropeDirection.y, ropeDirection.x);
        
        float perpendicularity = 1.0f - Mathf.Abs(Vector2.Dot(releaseVelocity.normalized, ropeDirection));
        
        float dynamicUpwardBoost = CalculateUpwardBoostAmount();
        
        if (releaseVelocity.magnitude < 3f)
        {
            float directionSign = Mathf.Sign(tangentialDir.x);
            if (hasAppliedInput && timeSinceLastInput < 0.5f)
            {
                directionSign = Mathf.Sign(lastHorizontalInput);
            }
            releaseVelocity = new Vector2(directionSign * 5f, 0);
        }
        
        bool grappleAbovePlayer = lastGrapplePoint.y > transform.position.y + 0.5f;
        bool isPendulumSwing = grappleAbovePlayer && Mathf.Abs(lastSwingVelocity.x) > 2f;
        if (isPendulumSwing)
        {
            float horizontalVelocity = lastSwingVelocity.x * pendulumBoostMultiplier;
            boostedVelocity = new Vector2(horizontalVelocity, dynamicUpwardBoost * pendulumBoostMultiplier);
            
            rb.velocity = ClampVelocity(boostedVelocity);
            Debug.Log($"[Pendulum Swing] Applied pendulum boost: {boostedVelocity} | Upward boost: {dynamicUpwardBoost} | Multiplier: {pendulumBoostMultiplier}");
            return;
        }
        
        bool canApplyApexBoost = !apexOpportunityPassed && !hasGivenApexBoost;
        bool isExactApex = wasAtApex && apexBoostEnabled && canApplyApexBoost;
        bool isNearApex = wasNearApex && apexBoostEnabled && canApplyApexBoost;
        
        bool isApexRelease = (isExactApex || isNearApex) && hasAppliedInput && timeSinceLastInput < 0.5f;
        
        if (wasAtApex || wasNearApex)
        {
            Debug.Log($"[Apex Check] wasAtApex: {wasAtApex}, wasNearApex: {wasNearApex}, " +
                     $"apexOpportunityPassed: {apexOpportunityPassed}, hasGivenApexBoost: {hasGivenApexBoost}, " +
                     $"canApply: {canApplyApexBoost}, isApexRelease: {isApexRelease}");
        }
        
        if (isApexRelease)
        {
            hasGivenApexBoost = true;
            
            float apexSwingQualityMultiplier = Mathf.Lerp(1.2f, 2.0f, perpendicularity);
            float skillApexMultiplier = isExactApex ? apexBoostAmount : Mathf.Lerp(1.3f, apexBoostAmount, 0.7f);
            
            Vector2 apexTangentialVelocity = Vector2.Dot(releaseVelocity, tangentialDir) * tangentialDir;
            
            boostedVelocity = apexTangentialVelocity * releaseBoostMultiplier * skillApexMultiplier * apexSwingQualityMultiplier;
            
            boostedVelocity += releaseVelocity * 0.3f;
            
            boostedVelocity += Vector2.up * dynamicUpwardBoost * (isExactApex ? 1.5f : 1.3f);
            
            boostedVelocity += new Vector2(Mathf.Sign(lastHorizontalInput) * (isExactApex ? 3f : 2f), 0);
            
            rb.velocity = ClampVelocity(boostedVelocity);
            Debug.Log($"[Apex Input Boost] Applied {(isExactApex ? "exact" : "near")} apex boost: {boostedVelocity} | Upward boost: {dynamicUpwardBoost}");
            return;
        }
        
        Vector2 tangentialVelocity = Vector2.Dot(releaseVelocity, tangentialDir) * tangentialDir;
        
        float arcBoostMultiplier = Mathf.Lerp(1.2f, 1.8f, perpendicularity);
        boostedVelocity = tangentialVelocity * arcBoostMultiplier;
        
        boostedVelocity += releaseVelocity * 0.25f;
        
        boostedVelocity += Vector2.up * dynamicUpwardBoost * 0.7f;
        
        bool isPassiveSwing = !hasAppliedInput || timeSinceLastInput > 0.5f;
        if (isPassiveSwing)
        {
            boostedVelocity *= passiveSwingMultiplier;
            
            rb.velocity = ClampVelocity(boostedVelocity);
            Debug.Log($"[Passive Swing] Applied arc boost: {boostedVelocity} | Upward boost: {dynamicUpwardBoost}");
            return;
        }
        
        else if (hasAppliedInput)
        {
            boostedVelocity *= standardBoostMultiplier;
            boostedVelocity += new Vector2(Mathf.Sign(lastHorizontalInput) * 3f, 0);
            
            rb.velocity = ClampVelocity(boostedVelocity);
            Debug.Log($"[Standard Input Boost] Applied arc + directional boost: {boostedVelocity} | Upward boost: {dynamicUpwardBoost}");
            return;
        }
        
        rb.velocity = ClampVelocity(releaseVelocity * 1.2f + Vector2.up * dynamicUpwardBoost * 0.5f);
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
        float horizontalInput;
        if (useRawInput) {
            horizontalInput = Input.GetAxisRaw("Horizontal");
        } else {
            horizontalInput = movementController != null ? 
                movementController.GetHorizontalInput() : 
                Input.GetAxisRaw("Horizontal");
        }
            
        if (Mathf.Abs(horizontalInput) < 0.1f)
        {
            ApplyNaturalArcMotion();
            return;
        }
        
        Vector2 vectorToGrapplePoint = grapplingGun.grapplePoint - (Vector2)transform.position;
        float distanceToGrapplePoint = vectorToGrapplePoint.magnitude;
        Vector2 dirToGrapplePoint = vectorToGrapplePoint / distanceToGrapplePoint;
        
        float swingAngle = Mathf.Atan2(vectorToGrapplePoint.y, vectorToGrapplePoint.x) * Mathf.Rad2Deg;
        
        Vector2 perpendicularDir;
        
        if (horizontalInput < 0)
        {
            perpendicularDir = new Vector2(-dirToGrapplePoint.y, dirToGrapplePoint.x);
        }
        else
        {
            perpendicularDir = new Vector2(dirToGrapplePoint.y, -dirToGrapplePoint.x);
        }
        
        Vector2 radialVelocity = Vector2.Dot(rb.velocity, dirToGrapplePoint) * dirToGrapplePoint;
        Vector2 tangentialVelocity = rb.velocity - radialVelocity;
        float tangentialSpeed = tangentialVelocity.magnitude;
        
        float heightRatio = (transform.position.y - grapplingGun.grapplePoint.y) / distanceToGrapplePoint;
        
        bool isAboveAttachment = transform.position.y > grapplingGun.grapplePoint.y;
        
        float heightMultiplier = Mathf.Clamp01(1.0f - heightRatio);
        
        float absoluteVerticalAngle = Mathf.Abs(90f - Mathf.Abs(swingAngle));
        float angleDampingFactor = 1.0f;
        
        if (absoluteVerticalAngle > maxVerticalAngleThreshold)
        {
            float angleRatio = (absoluteVerticalAngle - maxVerticalAngleThreshold) / 
                              (90f - maxVerticalAngleThreshold);
            angleDampingFactor = Mathf.Lerp(1.0f, highAngleDamping, angleRatio);
        }

        float attachmentDampingFactor = isAboveAttachment ? aboveAttachmentDamping : 1.0f;
        
        float speedRatio = Mathf.Clamp01(tangentialSpeed / maxSwingSpeed);
        
        float adjustedForce = swingForce * (1f - speedRatio) * heightMultiplier * 
                             angleDampingFactor * attachmentDampingFactor;

        float upwardFactor = Mathf.Clamp01(1.0f - absoluteVerticalAngle / 90f);
        Vector2 upwardForce = Vector2.up * adjustedForce * upwardBoost * upwardFactor;
        
        Vector2 pendulumInfluence = CalculatePendulumDirection() * adjustedForce * naturalArcBias;
        
        rb.AddForce(perpendicularDir * adjustedForce, ForceMode2D.Force);
        rb.AddForce(upwardForce, ForceMode2D.Force);
        rb.AddForce(pendulumInfluence, ForceMode2D.Force);
    }
    
    private void ApplyNaturalArcMotion()
    {
        Vector2 pendulumDir = CalculatePendulumDirection();
        
        float naturalForce = swingForce * 0.15f;
        
        rb.AddForce(pendulumDir * naturalForce, ForceMode2D.Force);
    }
    
    private Vector2 CalculatePendulumDirection()
    {
        Vector2 toAttachment = grapplingGun.grapplePoint - (Vector2)transform.position;
        float angle = Mathf.Atan2(toAttachment.y, toAttachment.x) * Mathf.Rad2Deg;
        
        Vector2 gravityDirection = Physics2D.gravity.normalized;
        Vector2 normalToRope = new Vector2(-toAttachment.y, toAttachment.x).normalized;
        
        if (Vector2.Dot(normalToRope, gravityDirection) > 0)
        {
            normalToRope = -normalToRope;
        }
        
        return normalToRope;
    }
}
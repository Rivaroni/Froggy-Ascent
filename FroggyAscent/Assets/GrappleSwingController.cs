using UnityEngine;

public class GrappleSwingController : MonoBehaviour
{
    [Header("Swing Momentum Settings")]
    public float swingForce = 12f;
    public float maxSwingSpeed = 15f;
    public float arcMultiplier = 0.2f;
    public float upwardBoost = 0.3f;
    public bool useRawInput = false;
    
    [Header("Release Boost Settings")]
    public float releaseBoostMultiplier = 1.5f;
    public float upwardReleaseBoost = 5f;
    public float maxReleaseVelocity = 25f;
    public bool apexBoostEnabled = true;
    public float passiveSwingMultiplier = 1.2f;
    
    private Rigidbody2D rb;
    private PlayerGrappleController grappleController;
    private GrapplingGun grapplingGun;
    private PlayerMovementController movementController;
    
    private bool isSwinging = false;
    private Vector2 swingDirection = Vector2.zero;
    private bool hasAppliedInput = false;
    private float timeSinceLastInput = 0f;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        grappleController = GetComponent<PlayerGrappleController>();
        movementController = GetComponent<PlayerMovementController>();
        grapplingGun = grappleController.grapplingGun;
    }
    
    private bool wasSwinging = false;
    private Vector2 lastSwingVelocity;
    private bool wasAtApex = false;
    private float verticalVelocityThreshold = 2.0f;
    private Vector2 lastGrapplePoint;
    private Vector2 lastGrappleDirection;
    private float swingDuration = 0f;

    private void Update()
    {
        bool isGrappling = grappleController.GetCurrentState() == PlayerGrappleController.GrappleState.Connected ||
                         grappleController.GetCurrentState() == PlayerGrappleController.GrappleState.Pulling;
        
        float horizontalInput = useRawInput ? 
            Input.GetAxisRaw("Horizontal") : 
            (movementController != null ? movementController.GetHorizontalInput() : Input.GetAxisRaw("Horizontal"));
            
        if (Mathf.Abs(horizontalInput) > 0.1f)
        {
            hasAppliedInput = true;
            timeSinceLastInput = 0f;
        }
        else if (hasAppliedInput)
        {
            timeSinceLastInput += Time.deltaTime;
        }
        
        wasSwinging = isSwinging;
        
        isSwinging = isGrappling && grapplingGun && grapplingGun.m_springJoint2D && grapplingGun.m_springJoint2D.enabled;
        
        if (isSwinging)
        {
            swingDuration += Time.deltaTime;
            
            wasAtApex = Mathf.Abs(rb.velocity.y) < verticalVelocityThreshold;
            lastSwingVelocity = rb.velocity;
            lastGrapplePoint = grapplingGun.grapplePoint;
            lastGrappleDirection = (lastGrapplePoint - (Vector2)transform.position).normalized;
        }
        else
        {
            swingDuration = 0f;
        }
        
        if (wasSwinging && !isSwinging)
        {
            Debug.Log($"[Grapple Release] Current velocity before processing: {rb.velocity}");
            
            if (IsActuallySwinging())
            {
                Debug.Log("[Grapple Release] Applying swing boost");
                ApplyReleaseBoost();
            }
            else
            {
                Debug.Log("[Grapple Release] Wall grapple detected - preserving existing momentum");
                Vector2 preservedVelocity = lastSwingVelocity;
                rb.velocity = preservedVelocity;
            }
            
            Debug.Log($"[Grapple Release] Final velocity after processing: {rb.velocity}");
            
            hasAppliedInput = false;
            timeSinceLastInput = 0f;
        }
    }
    
    private bool IsActuallySwinging()
    {
        Vector2 normalizedVelocity = lastSwingVelocity.normalized;
        Vector2 normalizedGrappleDir = lastGrappleDirection.normalized;
        float dotProduct = Vector2.Dot(normalizedVelocity, normalizedGrappleDir);
        
        bool hasArcMovement = Mathf.Abs(dotProduct) < 0.7f && lastSwingVelocity.magnitude > 5f;
        
        bool grappleAbovePlayer = lastGrapplePoint.y > transform.position.y + 0.5f;
        bool hasHorizontalVelocity = Mathf.Abs(lastSwingVelocity.x) > 3f;
        bool isPendulumSwing = grappleAbovePlayer && hasHorizontalVelocity;
        
        bool grappleBelowPlayer = lastGrapplePoint.y < transform.position.y - 0.5f;
        
        bool isSwinging = hasArcMovement || grappleBelowPlayer || isPendulumSwing || swingDuration > 0.3f;
        
        Debug.Log($"[Grapple Release] Dot: {dotProduct:F2}, Velocity: {lastSwingVelocity}, " +
                 $"Magnitude: {lastSwingVelocity.magnitude:F2}, Arc Movement: {hasArcMovement}, " +
                 $"Below: {grappleBelowPlayer}, Above: {grappleAbovePlayer}, " +
                 $"Horiz Vel: {hasHorizontalVelocity}, Duration: {swingDuration:F2}, IS_SWING: {isSwinging}");
        
        return isSwinging;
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
        Vector2 releaseVelocity = lastSwingVelocity;
        Vector2 boostedVelocity;
        bool isPassiveSwing = !hasAppliedInput || timeSinceLastInput > 0.5f;
        
        if (isPassiveSwing && releaseVelocity.magnitude > 3f)
        {
            boostedVelocity = releaseVelocity * passiveSwingMultiplier;
            boostedVelocity += Vector2.up * upwardReleaseBoost * 0.5f;
            
            if (boostedVelocity.magnitude > maxReleaseVelocity)
            {
                boostedVelocity = boostedVelocity.normalized * maxReleaseVelocity;
            }
            
            rb.velocity = boostedVelocity;
            Debug.Log($"[Passive Swing] Applied momentum preservation: {boostedVelocity}");
            return;
        }
        
        bool grappleAbovePlayer = lastGrapplePoint.y > transform.position.y + 0.5f;
        bool isPendulumSwing = grappleAbovePlayer && Mathf.Abs(lastSwingVelocity.x) > 3f;
       
        if (isPendulumSwing)
        {
            float horizontalVelocity = lastSwingVelocity.x * 1.3f;
            boostedVelocity = new Vector2(horizontalVelocity, upwardReleaseBoost * 1.3f);
            
            if (boostedVelocity.magnitude > maxReleaseVelocity)
            {
                boostedVelocity = boostedVelocity.normalized * maxReleaseVelocity;
            }
            
            rb.velocity = boostedVelocity;
            return;
        }
        
        bool isAtApex = wasAtApex && apexBoostEnabled;
        
        Vector2 ropeDirection = ((Vector2)transform.position - grapplingGun.grapplePoint).normalized;
        
        float perpendicularity = 1.0f - Mathf.Abs(Vector2.Dot(releaseVelocity.normalized, ropeDirection));
        
        float swingQualityMultiplier = Mathf.Lerp(0.8f, 1.5f, perpendicularity);
        
        Vector2 tangentialDir = new Vector2(-ropeDirection.y, ropeDirection.x);
        
        float apexMultiplier = isAtApex ? 1.5f : 1.0f;
        
        Vector2 tangentialVelocity = Vector2.Dot(releaseVelocity, tangentialDir) * tangentialDir;
        
        boostedVelocity = tangentialVelocity * releaseBoostMultiplier * apexMultiplier * swingQualityMultiplier;
        
        boostedVelocity += releaseVelocity * 0.3f;
        
        boostedVelocity += Vector2.up * upwardReleaseBoost * apexMultiplier;
        
        if (boostedVelocity.magnitude > maxReleaseVelocity)
        {
            boostedVelocity = boostedVelocity.normalized * maxReleaseVelocity;
        }
        
        Debug.Log($"[Boost] Perpendicularity: {perpendicularity:F2}, Swing Quality: {swingQualityMultiplier:F2}, Boosted: {boostedVelocity}");
        
        rb.velocity = boostedVelocity;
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
            return;
        }
        
        Vector2 vectorToGrapplePoint = grapplingGun.grapplePoint - (Vector2)transform.position;
        float distanceToGrapplePoint = vectorToGrapplePoint.magnitude;
        Vector2 dirToGrapplePoint = vectorToGrapplePoint / distanceToGrapplePoint;
        
        float swingAngle = Mathf.Atan2(vectorToGrapplePoint.y, vectorToGrapplePoint.x);
        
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
        
        float heightMultiplier = Mathf.Clamp01(1.0f - heightRatio);
        float speedRatio = Mathf.Clamp01(tangentialSpeed / maxSwingSpeed);
        
        float adjustedForce = swingForce * (1f - speedRatio) * (1f + heightMultiplier);
        
        Vector2 upwardForce = Vector2.up * adjustedForce * upwardBoost;
        
        rb.AddForce(perpendicularDir * adjustedForce, ForceMode2D.Force);
        rb.AddForce(upwardForce, ForceMode2D.Force);
    }
}
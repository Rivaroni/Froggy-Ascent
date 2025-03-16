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

        wasSwinging = isSwinging;
        isSwinging = isGrappling && grapplingGun && grapplingGun.m_springJoint2D && grapplingGun.m_springJoint2D.enabled;

        if (isSwinging && !wasSwinging)
        {
            CheckInitialWallAttachment();
        }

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

        if (wasSwinging && !isSwinging)
        {
            if (isAttachedToWall)
            {
                rb.velocity = lastSwingVelocity;
            }
            else if (IsActuallySwinging())
            {
                ApplyReleaseBoost();
            }
            else
            {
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

        bool isSwingingUpward = releaseVelocity.y > 2.0f;

        bool isSwingingFromBelow = lastGrapplePoint.y > transform.position.y + 1.0f;

        if (Vector2.Dot(tangentialDir, releaseVelocity) < 0)
        {
            tangentialDir = -tangentialDir;
        }

        Vector2 tangentialVelocity = Vector2.Dot(releaseVelocity, tangentialDir) * tangentialDir;

        float horizontalInput;
        if (useRawInput)
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");
        }
        else
        {
            horizontalInput = movementController != null ?
                movementController.GetHorizontalInput() :
                Input.GetAxisRaw("Horizontal");
        }

        bool isPassiveSwing = Mathf.Abs(horizontalInput) < 0.1f;

        Vector2 pendulumDir = CalculatePendulumDirection();

        if (isPassiveSwing)
        {
            float swingSpeed = Mathf.Max(5f, releaseVelocity.magnitude);

            Vector2 combinedDir = (tangentialDir + pendulumDir).normalized;

            Vector2 naturalBoost = combinedDir * swingSpeed * releaseMultiplier * 1.6f;

            naturalBoost += Vector2.up * upwardReleaseBoost * 1.5f;

            naturalBoost += releaseVelocity * 0.2f;

            rb.velocity = ClampVelocity(naturalBoost);
            return;
        }

        float dynamicBoostMultiplier = releaseMultiplier;

        if (isSwingingFromBelow)
        {
            dynamicBoostMultiplier *= 1.4f;
        }

        if (isSwingingUpward)
        {
            dynamicBoostMultiplier *= 1.3f;
        }

        float dynamicUpwardBoost = upwardReleaseBoost;

        if (isSwingingFromBelow)
        {
            dynamicUpwardBoost *= 1.5f;
        }

        Vector2 boostedVelocity = tangentialVelocity * dynamicBoostMultiplier;

        boostedVelocity += releaseVelocity * 0.3f;

        if (isSwingingUpward)
        {
            boostedVelocity += Vector2.up * dynamicUpwardBoost * 1.2f;
        }
        else
        {
            boostedVelocity += Vector2.up * dynamicUpwardBoost;
        }

        if (isSwingingFromBelow && Mathf.Abs(releaseVelocity.x) > 3.0f)
        {
            float horizontalBoost = 3.0f * Mathf.Sign(releaseVelocity.x);
            boostedVelocity += new Vector2(horizontalBoost, 0);
        }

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
        float horizontalInput;
        if (useRawInput)
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");
        }
        else
        {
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
        Vector2 gravityDirection = Physics2D.gravity.normalized;
        Vector2 normalToRope = new Vector2(-toAttachment.y, toAttachment.x).normalized;

        if (Vector2.Dot(normalToRope, gravityDirection) > 0)
        {
            normalToRope = -normalToRope;
        }

        return normalToRope;
    }
}
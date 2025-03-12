using UnityEngine;

public class PlayerGrappleController : MonoBehaviour
{
    [Header("Grapple Settings")]
    public float minAngle = -45f;
    public float maxAngle = 45f;
    public float maxChargeTime = 1.5f; // Maximum charge time in seconds

    [Header("References")]
    public GrapplingGun grapplingGun;
    public LineRenderer aimLineRenderer;
    public int aimLinePoints = 20;
    public float aimLineLength = 15f; // Match grapple length

    private GrappleState currentState = GrappleState.Idle;
    private float currentAngle = 0f;
    private float chargeAmount = 0f;
    private bool isFacingRight = true;
    private Vector2 shootDirection;

    public enum GrappleState
    {
        Idle,
        Charging,
        Shooting,
        Connected,
        Pulling,
        Retracting
    }

    private void Awake()
    {
        SetupLineRenderer();

        if (aimLineRenderer)
        {
            aimLineRenderer.positionCount = aimLinePoints;
            aimLineRenderer.enabled = false;
        }
    }

    private void SetupLineRenderer()
    {
        // Setup aim line renderer if not assigned
        if (aimLineRenderer == null)
        {
            aimLineRenderer = gameObject.AddComponent<LineRenderer>();
            aimLineRenderer.startWidth = 0.05f;
            aimLineRenderer.endWidth = 0.05f;
            aimLineRenderer.positionCount = aimLinePoints;
            aimLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            aimLineRenderer.startColor = Color.yellow;
            aimLineRenderer.endColor = Color.yellow;
            aimLineRenderer.enabled = false;
        }
    }

    private void OnEnable()
    {
        // Reset state when enabled
        currentState = GrappleState.Idle;
        if (aimLineRenderer)
            aimLineRenderer.enabled = false;
    }

    private void OnDisable()
    {
        if (aimLineRenderer)
            aimLineRenderer.enabled = false;

        // Make sure to disable the grappling gun functionality when switching modes
        if (grapplingGun)
        {
            if (grapplingGun.grappleRope)
                grapplingGun.grappleRope.enabled = false;

            if (grapplingGun.m_springJoint2D)
                grapplingGun.m_springJoint2D.enabled = false;
        }
    }

    private void Update()
    {
        // Check player orientation based on sprite scale
        isFacingRight = transform.localScale.x > 0;

        // Only draw aim line if charging
        if (currentState == GrappleState.Charging && aimLineRenderer)
        {
            DrawAimLine();
        }

        // Check if we're in auto-retract mode from the GrapplingGun
        if (currentState == GrappleState.Shooting && grapplingGun &&
            grapplingGun.grappleRope && !grapplingGun.grappleRope.enabled)
        {
            currentState = GrappleState.Idle;
        }

        // Single button press to release the grapple when in Connected or Pulling state
        if ((currentState == GrappleState.Connected || currentState == GrappleState.Pulling) &&
            Input.GetButtonDown("Jump"))
        {
            ReleaseGrapple();
        }
    }

    public void StartCharging()
    {
        if (currentState != GrappleState.Idle) return;

        currentState = GrappleState.Charging;
        chargeAmount = 0f;
        currentAngle = 0f;

        // Show aim line
        if (aimLineRenderer)
            aimLineRenderer.enabled = true;

        // Make sure the grappling gun's rope is disabled
        if (grapplingGun && grapplingGun.grappleRope)
            grapplingGun.grappleRope.enabled = false;
    }

    public void ChargeGrapple(float horizontalInput)
{
    if (currentState != GrappleState.Charging) return;
    
    // Increase charge amount over time
    chargeAmount += Time.deltaTime / maxChargeTime;
    chargeAmount = Mathf.Clamp01(chargeAmount);
    
    // Calculate angle based on charge and horizontal input
    float targetAngle = Mathf.Lerp(0, maxAngle, chargeAmount);
    
    // Check facing direction by scale.x
    bool isPlayerFacingLeft = transform.localScale.x < 0;
    
    if (Mathf.Abs(horizontalInput) > 0.1f)
    {
        // Same logic regardless of facing direction
        // Right input = down, left input = up
        currentAngle = horizontalInput > 0 ? -targetAngle : targetAngle;
    }
    else
    {
        // No horizontal input -> angle goes up as charge increases
        currentAngle = Mathf.Lerp(0, 80, chargeAmount);
    }
    
    // Apply rotation to gun pivot
    if (grapplingGun && grapplingGun.gunPivot)
    {
        // Reset rotation
        grapplingGun.gunPivot.localRotation = Quaternion.identity;
        
        // Same rotation regardless of facing direction
        grapplingGun.gunPivot.Rotate(0, 0, currentAngle);
    }
}

    private void CalculateShootDirection()
    {
        // Get the pivot's "right" direction
        Vector2 pivotDirection = grapplingGun.gunPivot.right;

        // When facing left, we need to flip the X component of the direction
        if (!isFacingRight)
        {
            pivotDirection = new Vector2(-pivotDirection.x, pivotDirection.y);
        }

        shootDirection = pivotDirection;
    }

    public void ShootGrapple()
{
    if (currentState != GrappleState.Charging) return;
    
    // Hide aim line
    if (aimLineRenderer)
        aimLineRenderer.enabled = false;
    
    currentState = GrappleState.Shooting;
    
    // Check facing direction
    bool isPlayerFacingLeft = transform.localScale.x < 0;
    
    // Calculate the angle in radians
    float angleInRadians = currentAngle * Mathf.Deg2Rad;
    
    // Calculate direction based on facing and angle
    Vector2 direction;
    if (!isPlayerFacingLeft)
    {
        // When facing right, use standard trig
        direction = new Vector2(
            Mathf.Cos(angleInRadians), 
            Mathf.Sin(angleInRadians)
        );
    }
    else
    {
        // When facing left, mirror the X component
        direction = new Vector2(
            -Mathf.Cos(angleInRadians), 
            Mathf.Sin(angleInRadians)
        );
    }
    
    // Let the GrapplingGun handle everything
    if (grapplingGun)
    {
        grapplingGun.SetGrapplePoint(direction);
        grapplingGun.Grapple();
        
        // Check if connected
        if (grapplingGun.m_springJoint2D.enabled)
        {
            currentState = GrappleState.Connected;
            PullTowardsGrapple();
        }
    }
}

    public void PullTowardsGrapple()
    {
        if (currentState != GrappleState.Connected || !grapplingGun || !grapplingGun.m_springJoint2D.enabled)
            return;

        currentState = GrappleState.Pulling;

        // The GrapplingGun already handles the pulling through its SpringJoint2D
        if (grapplingGun && grapplingGun.m_springJoint2D)
        {
            // Adjust spring parameters for a stronger pull
            grapplingGun.m_springJoint2D.frequency = 2f; // Stronger spring
            grapplingGun.m_springJoint2D.distance = 0.1f; // Pull closer to the point
        }
    }

    public void ReleaseGrapple()
    {
        if (currentState != GrappleState.Pulling && currentState != GrappleState.Connected)
            return;

        // Disable the grapple rope and spring joint
        if (grapplingGun)
        {
            grapplingGun.grappleRope.enabled = false;
            grapplingGun.m_springJoint2D.enabled = false;

            // Reset gravity in case it was changed
            if (grapplingGun.m_rigidbody)
                grapplingGun.m_rigidbody.gravityScale = 4f;
        }

        currentState = GrappleState.Idle;
    }

private void DrawAimLine()
{
    if (!aimLineRenderer || !grapplingGun || !grapplingGun.firePoint) return;
    
    // Check facing direction
    bool isPlayerFacingLeft = transform.localScale.x < 0;
    
    // Calculate the angle in radians
    float angleInRadians = currentAngle * Mathf.Deg2Rad;
    
    // Calculate direction based on facing and angle
    Vector2 direction;
    if (!isPlayerFacingLeft)
    {
        // When facing right, use standard trig
        direction = new Vector2(
            Mathf.Cos(angleInRadians), 
            Mathf.Sin(angleInRadians)
        );
    }
    else
    {
        // When facing left, mirror the X component
        direction = new Vector2(
            -Mathf.Cos(angleInRadians), 
            Mathf.Sin(angleInRadians)
        );
    }
    
    Vector3 startPoint = grapplingGun.firePoint.position;
    float lineLength = grapplingGun.maxDistnace > 0 ? grapplingGun.maxDistnace : aimLineLength;
    
    for (int i = 0; i < aimLinePoints; i++)
    {
        float t = i / (float)(aimLinePoints - 1);
        Vector3 point = startPoint + (Vector3)(direction * lineLength * t);
        aimLineRenderer.SetPosition(i, point);
    }
}

    public GrappleState GetCurrentState()
    {
        return currentState;
    }
}
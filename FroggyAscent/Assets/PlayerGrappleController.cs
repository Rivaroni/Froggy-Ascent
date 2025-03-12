using UnityEngine;

public class PlayerGrappleController : MonoBehaviour
{
    [Header("Grapple Settings")]
    public float minAngle = -45f;
    public float maxAngle = 45f;
    public float maxChargeTime = 1.5f; // Maximum charge time in seconds
    
    [Header("Input Buffer Settings")]
    public float inputBufferDuration = 0.2f;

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
    
    // Input buffer variables
    private float storedHorizontalInput = 0f;
    private float bufferedHorizontalInput = 0f;
    private float inputBufferTimer = 0f;
    private bool isBufferActive = false;
    
    // Direction handling
    private int direction = 1; // 1 for right, -1 for left

    // Component references
    private PlayerMovementController movementController;
    private Rigidbody2D rb;
    private PlayerAnimationController animationController;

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
        
        // Get references to required components
        movementController = GetComponent<PlayerMovementController>();
        rb = GetComponent<Rigidbody2D>();
        animationController = GetComponent<PlayerAnimationController>();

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
        
        // Update input buffer timer
        if (isBufferActive && inputBufferTimer > 0f)
        {
            inputBufferTimer -= Time.deltaTime;
            
            if (inputBufferTimer <= 0f && currentState == GrappleState.Charging)
            {
                // Buffer expired, reset to no input
                storedHorizontalInput = 0f;
                isBufferActive = false;
            }
        }
    }

    public void StartCharging()
    {
        if (currentState != GrappleState.Idle) return;

        currentState = GrappleState.Charging;
        chargeAmount = 0f;
        currentAngle = 0f;
        storedHorizontalInput = 0f;
        bufferedHorizontalInput = 0f;
        inputBufferTimer = 0f;
        isBufferActive = false;
        
        // Set initial direction from current scale
        direction = transform.localScale.x > 0 ? 1 : -1;
        
        // Stop movement when charging
        if (movementController != null)
        {
            movementController.Stop();
        }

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
        
        // Stop movement during charging
        if (movementController != null)
        {
            movementController.Stop();
        }
        
        // Increase charge amount over time
        chargeAmount += Time.deltaTime / maxChargeTime;
        chargeAmount = Mathf.Clamp01(chargeAmount);
        
        // Input handling with buffer
        if (!Mathf.Approximately(horizontalInput, 0f))
        {
            // Player is actively providing input
            isBufferActive = false;
            
            // Store the input for direction flipping in PlayerController
            storedHorizontalInput = horizontalInput;
            
            // Check for direction change - just like in the jump controller
            if (horizontalInput * direction < 0)
            {
                // Input is opposite to current direction, let PlayerController handle the flip
                // Note: we don't flip here, this happens in PlayerController's FlipSprite() method
            }
            
            // Check if we need to buffer for direction changes
            if (inputBufferTimer <= 0)
            {
                bufferedHorizontalInput = horizontalInput;
            }
        }
        else if (!isBufferActive && !Mathf.Approximately(storedHorizontalInput, 0f))
        {
            // Player just released input, start buffer
            bufferedHorizontalInput = storedHorizontalInput;
            inputBufferTimer = inputBufferDuration;
            isBufferActive = true;
        }
        
        // Calculate angle based on stored input
        float targetAngle = Mathf.Lerp(0, maxAngle, chargeAmount);
        float maxGrappleAngle = 80f; // Maximum angle for directional input
        
        // We'll use stored horizontal input to determine angle
        if (Mathf.Abs(storedHorizontalInput) > 0.1f)
        {
            // For directional input, cap at 80 degrees
            if (storedHorizontalInput > 0)
            {
                // Right input = angle down
                 currentAngle = Mathf.Min(targetAngle, maxGrappleAngle);
            }
            else
            {
                // Left input = angle up
                currentAngle = Mathf.Min(targetAngle, maxGrappleAngle);
            }
        }
        else
        {
            // No horizontal input -> point straight up (90 degrees)
            currentAngle = 90f;
        }
        
        // Apply rotation to gun pivot
        if (grapplingGun && grapplingGun.gunPivot)
        {
            // Reset rotation
            grapplingGun.gunPivot.localRotation = Quaternion.identity;
            
            // Apply rotation based on input direction and facing
            bool isLeft = direction < 0;
            
            if (Mathf.Approximately(currentAngle, 90f))
            {
                // Straight up (90 degrees)
                grapplingGun.gunPivot.Rotate(0, 0, 90f);
            }
            else if (storedHorizontalInput > 0)
            {
                // Right input - angle down
                grapplingGun.gunPivot.Rotate(0, 0, isLeft ? currentAngle : currentAngle);
            }
            else if (storedHorizontalInput < 0)
            {
                // Left input - angle up
                grapplingGun.gunPivot.Rotate(0, 0, isLeft ? currentAngle : currentAngle);
            }
        }
    }

    public int GetDirection()
    {
        return direction;
    }
    
    public void SetDirection(int newDirection)
    {
        direction = newDirection;
    }

    private void CalculateShootDirection()
    {
        float angleToUse;
        
        // If no horizontal input, always shoot straight up regardless of chargeAmount
        if (Mathf.Approximately(storedHorizontalInput, 0f))
        {
            angleToUse = 90f; // Straight up
        }
        else
        {
            // Use the absolute value to avoid negative angles
            angleToUse = Mathf.Abs(currentAngle);
        }
        
        // Convert to radians
        float angleInRadians = angleToUse * Mathf.Deg2Rad;
        
        // Check facing direction from our direction variable
        bool isPlayerFacingLeft = direction < 0;
        
        // For straight up (90 degrees), cos is 0 and sin is 1
        if (Mathf.Approximately(angleToUse, 90f))
        {
            shootDirection = new Vector2(0f, 1f);
        }
        else if (storedHorizontalInput > 0)
        {
            // Right input - shoot down-right or down-left based on facing
            if (!isPlayerFacingLeft)
            {
                shootDirection = new Vector2(
                    Mathf.Cos(angleInRadians), 
                    Mathf.Sin(angleInRadians) // Negative sin to go downward
                );
            }
            else
            {
                shootDirection = new Vector2(
                    Mathf.Cos(angleInRadians), 
                    Mathf.Sin(angleInRadians) // Negative sin to go downward
                );
            }
        }
        else if (!isPlayerFacingLeft)
        {
            // When facing right with positive angle
            shootDirection = new Vector2(
                Mathf.Cos(angleInRadians), 
                Mathf.Sin(angleInRadians)
            );
        }
        else
        {
            // When facing left with positive angle
            shootDirection = new Vector2(
                -Mathf.Cos(angleInRadians), 
                Mathf.Sin(angleInRadians)
            );
        }
        
        // Normalize to ensure consistent length
        shootDirection.Normalize();
    }

    public void ShootGrapple()
    {
        if (currentState != GrappleState.Charging) return;
        
        // Hide aim line
        if (aimLineRenderer)
            aimLineRenderer.enabled = false;
        
        currentState = GrappleState.Shooting;
        
        // Calculate the shoot direction
        CalculateShootDirection();
        
        // Let the GrapplingGun handle everything
        if (grapplingGun)
        {
            grapplingGun.SetGrapplePoint(shootDirection);
            grapplingGun.Grapple();
            
            // Check if connected
            if (grapplingGun.m_springJoint2D.enabled)
            {
                currentState = GrappleState.Connected;
                PullTowardsGrapple();
            }
        }
        
        // Reset input buffers
        storedHorizontalInput = 0f;
        bufferedHorizontalInput = 0f;
        inputBufferTimer = 0f;
        isBufferActive = false;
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
        
        // Get a temporary direction vector to use for the aim line
        Vector2 direction;
        
        // If no horizontal input, always point straight up
        if (Mathf.Approximately(storedHorizontalInput, 0f))
        {
            direction = new Vector2(0f, 1f);
        }
        else
        {
            // Similar logic to CalculateShootDirection to ensure consistency
            float angleToUse = Mathf.Abs(currentAngle);
            float angleInRadians = angleToUse * Mathf.Deg2Rad;
            bool isPlayerFacingLeft = this.direction < 0; // Use this.direction to refer to class member
            
            if (storedHorizontalInput > 0)
            {
                // Right input - angle down
                if (!isPlayerFacingLeft)
                {
                    direction = new Vector2(
                        Mathf.Cos(angleInRadians), 
                        Mathf.Sin(angleInRadians) // Negative sin for downward
                    );
                }
                else
                {
                    direction = new Vector2(
                        Mathf.Cos(angleInRadians), 
                        Mathf.Sin(angleInRadians) // Negative sin for downward
                    );
                }
            }
            else if (!isPlayerFacingLeft)
            {
                // When facing right with positive angle
                direction = new Vector2(
                    Mathf.Cos(angleInRadians), 
                    Mathf.Sin(angleInRadians)
                );
            }
            else
            {
                // When facing left with positive angle
                direction = new Vector2(
                    -Mathf.Cos(angleInRadians), 
                    Mathf.Sin(angleInRadians)
                );
            }
        }
        
        // Normalize the direction
        direction.Normalize();
        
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
    
    public bool IsCharging()
    {
        return currentState == GrappleState.Charging;
    }
    
    public float GetStoredHorizontalInput()
    {
        return storedHorizontalInput;
    }
}
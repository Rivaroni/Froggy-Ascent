using UnityEngine;

public class PlayerGrappleController : MonoBehaviour
{
    [Header("Grapple Settings")]
    public float minAngle = -45f;
    public float maxAngle = 45f;
    public float maxChargeTime = 1.5f;
    public float maxGrappleAngle = 80f;
    public bool showAimLine = true;

    [Header("Charge Oscillation")]
    public bool enableChargeOscillation = true;
    private bool isDischarging = false;

    [Header("Input Buffer Settings")]
    public float inputBufferDuration = 0.2f;

    [Header("References")]
    public GrapplingGun grapplingGun;
    public LineRenderer aimLineRenderer;
    public int aimLinePoints = 20;
    public float aimLineLength = 15f;
    public SpriteRenderer firePointSprite;

    [Header("Release Settings")]
    public float minBounce = 0.4f;
    public float maxBounce = 1.0f;
    public float horizontalReleaseMultiplier = 1.5f;
    public float maxVelocityForBounceCalc = 15f;

    private GrappleState currentState = GrappleState.Idle;
    private float currentAngle = 0f;
    private float chargeAmount = 0f;
    private bool isFacingRight = true;
    private Vector2 shootDirection;

    private float storedHorizontalInput = 0f;
    private float bufferedHorizontalInput = 0f;
    private float inputBufferTimer = 0f;
    private bool isBufferActive = false;

    private int direction = 1;

    private PlayerMovementController movementController;
    private Rigidbody2D rb;
    private PlayerAnimationController animationController;
    private PlayerCollisionController collisionController;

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

        movementController = GetComponent<PlayerMovementController>();
        rb = GetComponent<Rigidbody2D>();
        animationController = FindObjectOfType<PlayerAnimationController>();
        collisionController = GetComponent<PlayerCollisionController>();

        if (firePointSprite == null && grapplingGun != null && grapplingGun.firePoint != null)
        {
            firePointSprite = grapplingGun.firePoint.GetComponent<SpriteRenderer>();
        }

        if (firePointSprite != null)
        {
            firePointSprite.enabled = false;
        }

        if (aimLineRenderer)
        {
            aimLineRenderer.positionCount = aimLinePoints;
            aimLineRenderer.enabled = false;
        }
    }

    private void SetupLineRenderer()
    {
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
        currentState = GrappleState.Idle;
        if (aimLineRenderer)
            aimLineRenderer.enabled = false;

        if (firePointSprite != null)
            firePointSprite.enabled = false;
    }

    private void OnDisable()
    {
        if (aimLineRenderer)
            aimLineRenderer.enabled = false;

        if (firePointSprite != null)
            firePointSprite.enabled = false;

        if (grapplingGun)
        {
            if (grapplingGun.grappleRope)
                grapplingGun.grappleRope.enabled = false;

            if (grapplingGun.m_springJoint2D)
                grapplingGun.m_springJoint2D.enabled = false;
        }

        if (animationController != null)
        {
            animationController.SetTongueUp(false);
            animationController.SetTongue(false);
        }
    }

    private void Update()
    {
        isFacingRight = transform.localScale.x > 0;

        if (!collisionController.IsGrounded() && currentState == GrappleState.Charging)
        {
            CancelGrappleCharge();
            return;
        }

        if (currentState == GrappleState.Charging && aimLineRenderer && showAimLine)
        {
            DrawAimLine();
        }

        if (currentState == GrappleState.Shooting && grapplingGun &&
            grapplingGun.grappleRope && !grapplingGun.grappleRope.enabled)
        {
            currentState = GrappleState.Idle;
            if (firePointSprite != null)
                firePointSprite.enabled = false;

            if (animationController != null)
            {
                animationController.SetTongueUp(false);
                animationController.SetTongue(false);
            }
        }

        if ((currentState == GrappleState.Connected || currentState == GrappleState.Pulling) &&
            Input.GetButtonDown("Jump"))
        {
            ReleaseGrapple();
        }

        if (isBufferActive && inputBufferTimer > 0f)
        {
            inputBufferTimer -= Time.deltaTime;

            if (inputBufferTimer <= 0f && currentState == GrappleState.Charging)
            {
                storedHorizontalInput = 0f;
                isBufferActive = false;
            }
        }
    }

    public void StartCharging()
    {
        if (currentState != GrappleState.Idle) return;
        if (!collisionController.IsGrounded()) return;

        currentState = GrappleState.Charging;
        chargeAmount = 0f;
        currentAngle = 0f;
        storedHorizontalInput = 0f;
        bufferedHorizontalInput = 0f;
        inputBufferTimer = 0f;
        isBufferActive = false;
        isDischarging = false;

        direction = transform.localScale.x > 0 ? 1 : -1;

        if (movementController != null)
        {
            movementController.Stop();
        }

        if (animationController != null)
        {
            animationController.TriggerJumpStart();
            animationController.SetWalking(false);
            animationController.SetHit(false);
            animationController.SetTongueUp(false);
            animationController.SetTongue(false);
        }

        if (aimLineRenderer && showAimLine)
            aimLineRenderer.enabled = true;

        if (firePointSprite != null)
            firePointSprite.enabled = true;

        if (grapplingGun && grapplingGun.grappleRope)
            grapplingGun.grappleRope.enabled = false;
    }

    public void ChargeGrapple(float horizontalInput)
    {
        if (currentState != GrappleState.Charging) return;
        if (!collisionController.IsGrounded())
        {
            CancelGrappleCharge();
            return;
        }

        if (movementController != null)
        {
            movementController.Stop();
        }

        if (enableChargeOscillation)
        {
            if (!isDischarging)
            {
                chargeAmount += Time.deltaTime / maxChargeTime;
                if (chargeAmount >= 1.0f)
                {
                    chargeAmount = 1.0f;
                    isDischarging = true;
                }
            }
            else
            {
                chargeAmount -= Time.deltaTime / maxChargeTime;
                if (chargeAmount <= 0.0f)
                {
                    chargeAmount = 0.0f;
                    isDischarging = false;
                }
            }
        }
        else
        {
            chargeAmount += Time.deltaTime / maxChargeTime;
            chargeAmount = Mathf.Clamp01(chargeAmount);
        }

        if (!Mathf.Approximately(horizontalInput, 0f))
        {
            isBufferActive = false;
            storedHorizontalInput = horizontalInput;

            if (horizontalInput * direction < 0)
            {
            }

            if (inputBufferTimer <= 0)
            {
                bufferedHorizontalInput = horizontalInput;
            }
        }
        else if (!isBufferActive && !Mathf.Approximately(storedHorizontalInput, 0f))
        {
            bufferedHorizontalInput = storedHorizontalInput;
            inputBufferTimer = inputBufferDuration;
            isBufferActive = true;
        }

        float targetAngle = Mathf.Lerp(0, maxAngle, chargeAmount);

        if (Mathf.Abs(storedHorizontalInput) > 0.1f)
        {
            if (storedHorizontalInput > 0)
            {
                currentAngle = Mathf.Min(targetAngle, maxGrappleAngle);
            }
            else
            {
                currentAngle = Mathf.Min(targetAngle, maxGrappleAngle);
            }
        }
        else
        {
            currentAngle = 90f;
        }

        if (grapplingGun && grapplingGun.gunPivot)
        {
            grapplingGun.gunPivot.localRotation = Quaternion.identity;

            bool isLeft = direction < 0;

            if (Mathf.Approximately(currentAngle, 90f))
            {
                grapplingGun.gunPivot.Rotate(0, 0, 90f);
            }
            else if (storedHorizontalInput > 0)
            {
                grapplingGun.gunPivot.Rotate(0, 0, isLeft ? currentAngle : currentAngle);
            }
            else if (storedHorizontalInput < 0)
            {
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

        if (Mathf.Approximately(storedHorizontalInput, 0f))
        {
            angleToUse = 90f;
        }
        else
        {
            angleToUse = Mathf.Abs(currentAngle);
        }

        float angleInRadians = angleToUse * Mathf.Deg2Rad;

        bool isPlayerFacingLeft = direction < 0;

        if (Mathf.Approximately(angleToUse, 90f))
        {
            shootDirection = new Vector2(0f, 1f);
        }
        else if (storedHorizontalInput > 0)
        {
            if (!isPlayerFacingLeft)
            {
                shootDirection = new Vector2(
                    Mathf.Cos(angleInRadians),
                    Mathf.Sin(angleInRadians)
                );
            }
            else
            {
                shootDirection = new Vector2(
                    Mathf.Cos(angleInRadians),
                    Mathf.Sin(angleInRadians)
                );
            }
        }
        else if (!isPlayerFacingLeft)
        {
            shootDirection = new Vector2(
                Mathf.Cos(angleInRadians),
                Mathf.Sin(angleInRadians)
            );
        }
        else
        {
            shootDirection = new Vector2(
                -Mathf.Cos(angleInRadians),
                Mathf.Sin(angleInRadians)
            );
        }

        shootDirection.Normalize();
    }

    public void ShootGrapple()
    {
        if (currentState != GrappleState.Charging) return;
        if (!collisionController.IsGrounded())
        {
            CancelGrappleCharge();
            return;
        }

        if (aimLineRenderer)
            aimLineRenderer.enabled = false;

        if (firePointSprite != null)
            firePointSprite.enabled = false;

        currentState = GrappleState.Shooting;

        CalculateShootDirection();

        bool isTongueUp = Mathf.Approximately(shootDirection.x, 0f) && shootDirection.y > 0.9f;

        if (animationController != null)
        {
            if (isTongueUp)
            {
                animationController.SetTongueUp(true);
                animationController.SetTongue(false);
            }
            else
            {
                animationController.SetTongueUp(false);
                animationController.SetTongue(true);
            }

            animationController.TriggerJump();
        }

        if (grapplingGun)
        {
            grapplingGun.SetGrapplePoint(shootDirection);

            if (grapplingGun.validGrapple && grapplingGun.hitObject != null)
            {
                if (grapplingGun.hitObject.CompareTag("MovingPlatform"))
                {
                    transform.parent = grapplingGun.hitObject.transform;
                }
            }

            grapplingGun.Grapple();

            if (grapplingGun.m_springJoint2D.enabled)
            {
                currentState = GrappleState.Connected;
                PullTowardsGrapple();
            }
        }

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
    }

public void ReleaseGrapple()
{
    if (currentState != GrappleState.Pulling && currentState != GrappleState.Connected)
        return;

    if (transform.parent != null && transform.parent.CompareTag("MovingPlatform"))
    {
        transform.parent = null;
    }

        Vector2 releaseVelocity = Vector2.zero;
        if (grapplingGun && grapplingGun.m_rigidbody)
        {
            releaseVelocity = grapplingGun.m_rigidbody.velocity;
            
            // Apply horizontal multiplier to the release velocity
            releaseVelocity.x *= horizontalReleaseMultiplier;
            
            // Apply the modified velocity
            grapplingGun.m_rigidbody.velocity = releaseVelocity;
            
//            Debug.Log($"Grapple Release: Original velocity: {grapplingGun.m_rigidbody.velocity}, Modified horizontal: {releaseVelocity.x}");
        }

        // Always apply bounce material when releasing from grapple
        PlayerCollisionController collisionController = GetComponent<PlayerCollisionController>();
        if (collisionController != null)
        {
            // Calculate bounce value based on velocity magnitude
            float velocityMagnitude = releaseVelocity.magnitude;
            float bounceValue = Mathf.Lerp(minBounce, maxBounce, 
                               Mathf.Clamp01(velocityMagnitude / maxVelocityForBounceCalc));
            
            collisionController.SetBounciness(bounceValue);
            collisionController.SwitchToBounceMaterial();
            
          //  Debug.Log($"Grapple Release: Applied bounce of {bounceValue} with velocity {velocityMagnitude}");
        }

    // Handle direction flipping based on release velocity
    if (Mathf.Abs(releaseVelocity.x) > 0.5f)
    {
        int velocityDirection = releaseVelocity.x > 0 ? 1 : -1;

        if (direction != velocityDirection)
        {
            direction = velocityDirection;

            Vector3 newScale = transform.localScale;
            newScale.x = Mathf.Abs(newScale.x) * direction;
            transform.localScale = newScale;

            PlayerController playerController = GetComponent<PlayerController>();
            if (playerController != null)
            {
                if (playerController.canvasTransform != null)
                {
                    playerController.canvasTransform.localScale = new Vector3(
                        -transform.localScale.x,
                        playerController.canvasTransform.localScale.y,
                        playerController.canvasTransform.localScale.z);
                }
            }

            PlayerJumpController jumpController = GetComponent<PlayerJumpController>();
            if (jumpController != null)
            {
                jumpController.SetDirection(direction);
            }
        }
    }

    if (grapplingGun)
    {
        grapplingGun.ReleaseGrapple();

        if (grapplingGun.m_rigidbody)
            grapplingGun.m_rigidbody.gravityScale = 4f;
    }

    if (animationController != null)
    {
        animationController.SetTongueUp(false);
        animationController.SetTongue(false);
    }

    currentState = GrappleState.Idle;

    if (firePointSprite != null)
        firePointSprite.enabled = false;
}

    public void CancelGrappleCharge()
    {
        if (currentState != GrappleState.Charging) return;

        currentState = GrappleState.Idle;

        if (aimLineRenderer)
            aimLineRenderer.enabled = false;

        if (firePointSprite != null)
            firePointSprite.enabled = false;

        if (animationController != null)
        {
            animationController.SetTongueUp(false);
            animationController.SetTongue(false);
            animationController.TriggerCancelJumpCharge();
            animationController.ResetJumpStartTrigger();
        }

        storedHorizontalInput = 0f;
        bufferedHorizontalInput = 0f;
        inputBufferTimer = 0f;
        isBufferActive = false;
        chargeAmount = 0f;
        isDischarging = false;
    }

    private void DrawAimLine()
    {
        if (!aimLineRenderer || !grapplingGun || !grapplingGun.firePoint || !showAimLine) return;

        Vector2 direction;

        if (Mathf.Approximately(storedHorizontalInput, 0f))
        {
            direction = new Vector2(0f, 1f);
        }
        else
        {
            float angleToUse = Mathf.Abs(currentAngle);
            float angleInRadians = angleToUse * Mathf.Deg2Rad;
            bool isPlayerFacingLeft = this.direction < 0;

            if (storedHorizontalInput > 0)
            {
                if (!isPlayerFacingLeft)
                {
                    direction = new Vector2(
                        Mathf.Cos(angleInRadians),
                        Mathf.Sin(angleInRadians)
                    );
                }
                else
                {
                    direction = new Vector2(
                        Mathf.Cos(angleInRadians),
                        Mathf.Sin(angleInRadians)
                    );
                }
            }
            else if (!isPlayerFacingLeft)
            {
                direction = new Vector2(
                    Mathf.Cos(angleInRadians),
                    Mathf.Sin(angleInRadians)
                );
            }
            else
            {
                direction = new Vector2(
                    -Mathf.Cos(angleInRadians),
                    Mathf.Sin(angleInRadians)
                );
            }
        }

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

    public float GetChargeAmount()
    {
        return chargeAmount;
    }

    public bool IsDischarging()
    {
        return isDischarging;
    }
}
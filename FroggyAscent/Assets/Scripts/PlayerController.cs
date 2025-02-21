using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

[ExecuteAlways]
public class PlayerController : MonoBehaviour
{
    [Header("Player Settings")]
    public float speed = 5f;
    public float maxJumpForce = 20f;
    public float minJumpForce = 5f;
    public float jumpChargeRate = 15f;
    public float verticalJumpMultiplier = 0.8f;
    public int arcPoints = 30;
    public bool alwaysShowArcPreview = false;
    [Range(0f, 1f)]
    public float previewChargeRatio = 0.0f;
    public float horizontalJumpMultiplier = 1f;
    public float baseHorizontalVelocity = 10f;
    public Color arcStartColor = Color.yellow;
    public Color arcEndColor = Color.red;
    public float rayLength = 2f;
    public int numberOfRays = 3;
    public float raySpread = 0.4f;
    public LayerMask groundLayer;
    public Transform groundCheckPoint;
    public PhysicsMaterial2D bounceMat;
    public float maxBounceHorizontalVelocity = 10f;
    public PhysicsMaterial2D normalMat;

    [Header("Ice Physics Settings")]
    private bool isOnIce = false;
    public float iceAcceleration = 2f;
    public float iceDeceleration = 0.2f;
    public float minIceDeceleration = 0.5f;
    public float maxIceDeceleration = 5f;
    public float maxIceSpeed = 12f;
    public float iceTurnControl = 0.3f;
    private Vector2 iceVelocity;
    private bool wasOnIce;
    public float chargingDeceleration = 0.45f;
    private bool justLandedOnIce = false;

    public float movementSmoothing = 0.05f;

    public Vector2 groundCheckBoxSize = new Vector2(1f, 0.1f);
    public Vector2 groundCheckBoxOffset = new Vector2(0f, -0.5f);
    public float groundDetectionRadius = 0.5f;

    public float minBounce = 0.1f;
    public float maxBounce = 1.0f;

    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private bool isGrounded;
    private int direction = 1;
    private float horizontalInput;
    private bool isJumping = false;
    private bool isChargingJump = false;
    private float jumpForce;
    private float storedHorizontalInput;
    private Vector2 currentVelocity = Vector2.zero;
    private Animator animator;

    private Vector2 pendingJumpVelocity = Vector2.zero;
    private bool jumpPending = false;

    private static readonly string ANIM_GROUNDED = "Grounded";
    private static readonly string ANIM_HIT = "Hit";
    private static readonly string ANIM_JUMP = "Jump";
    private static readonly string ANIM_JUMP_START = "JumpStart";
    private static readonly string ANIM_IS_WALKING = "IsWalking";

    [Header("Jump UI")]
    public Transform canvasTransform;

    public GameObject arrowUp;
    public GameObject arrowLeft;
    public GameObject arrowRight;

    public RectTransform fillUp;
    public RectTransform fillLeft;
    public RectTransform fillRight;

    public float fillMinY = -89f;
    public float fillMaxY = 0f;

    [Header("UI Controls")]
    public Button leftButton;
    public Button rightButton;
    public Button jumpButton;

    private bool isLeftPressed = false;
    private bool isRightPressed = false;

    [Header("Slope Settings")]
    public PhysicsMaterial2D slopeMat;
    public float slopeThreshold = 0.95f;
    public float slopeSlideForce = 10f;
    public bool onSlope = false;

    public bool debugControls = false;

    [Header("Input Buffer Settings")]
    private float bufferedHorizontalInput = 0f;
    private float inputBufferTimer = 0f;
    public float inputBufferDuration = 0.2f;

    [Header("Falling Settings")]
    public float maxFallSpeed = -20f;

    public bool isGrappling = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();

        if (normalMat != null)
        {
            playerCollider.sharedMaterial = normalMat;
        }

        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        if (groundCheckPoint == null)
            groundCheckPoint = transform.Find("GroundCheck");

        SetupButtonListeners();
        UpdateJumpArrowUI();
    }

    void Update()
    {
        if(isGrappling)
            return;
        CheckGrounded();
        FlipSprite();

        HandleKeyboardInput();
        if (!debugControls)
            HandleButtonInput();

        if (isChargingJump)
        {
            UpdateJumpArrowUI();
        }
    }

    void FixedUpdate()
    {
        if(isGrappling)
            return;
        if (jumpPending)
        {
            rb.velocity = pendingJumpVelocity;
            jumpPending = false;
            isOnIce = false;
            iceVelocity = Vector2.zero;
            justLandedOnIce = false;
        }
        else if (isOnIce)
        {
            HandleIcePhysics();
        }
        else
        {
            if (wasOnIce)
            {
                rb.velocity = iceVelocity;
                iceVelocity = Vector2.zero;
            }
            if (rb.velocity.y < maxFallSpeed)
            {
                rb.velocity = new Vector2(rb.velocity.x, maxFallSpeed);
            }
            if (!CheckGroundBelow())
                SwitchToBounceMaterial();
            else
                SwitchToNormalMaterial();


            rb.velocity = new Vector2(Mathf.Clamp(rb.velocity.x, -maxBounceHorizontalVelocity, maxBounceHorizontalVelocity), rb.velocity.y);
        }

        wasOnIce = isOnIce;

    }

    void HandleIcePhysics()
    {
        float moveInput = horizontalInput;

        if (!wasOnIce)
        {
            iceVelocity = rb.velocity;
            float initialMomentum = Mathf.Abs(rb.velocity.x);
            maxIceSpeed = Mathf.Max(maxIceSpeed, initialMomentum * 1.2f);
        }

        if (isChargingJump)
        {
            iceVelocity.x = Mathf.MoveTowards(iceVelocity.x, 0, chargingDeceleration * Time.fixedDeltaTime);
        }
        else if (Mathf.Abs(moveInput) > 0.1f)
        {
            if (justLandedOnIce && Mathf.Abs(iceVelocity.x) > 0.2f)
            {

                iceVelocity.x = Mathf.MoveTowards(iceVelocity.x, 0, maxIceDeceleration * Time.fixedDeltaTime);
            }
            else
            {
                justLandedOnIce = false;
                float currentSpeedRatio = Mathf.Abs(iceVelocity.x) / maxIceSpeed;
                float dynamicAcceleration = iceAcceleration * (1f - Mathf.Clamp01(currentSpeedRatio * 0.5f));
                float acceleration = moveInput * dynamicAcceleration * Time.fixedDeltaTime;
                if (Mathf.Sign(moveInput) != Mathf.Sign(iceVelocity.x))
                {
                    float speedBasedTurnControl = iceTurnControl / (1f + Mathf.Abs(iceVelocity.x) * 0.2f);
                    acceleration *= speedBasedTurnControl;
                }
                iceVelocity.x += acceleration;
            }
        }
        else
        {
            if (justLandedOnIce)
            {
                iceVelocity.x = Mathf.MoveTowards(iceVelocity.x, 0, maxIceDeceleration * Time.fixedDeltaTime);
                if (Mathf.Abs(iceVelocity.x) < 0.01f)
                {
                    iceVelocity.x = 0;
                    justLandedOnIce = false;
                }
            }
            else
            {
                float walkingDeceleration = 0.15f;
                iceVelocity.x = Mathf.MoveTowards(iceVelocity.x, 0, walkingDeceleration * Time.fixedDeltaTime);
            }
        }

        iceVelocity.x = Mathf.Clamp(iceVelocity.x, -maxIceSpeed, maxIceSpeed);
        iceVelocity.y = rb.velocity.y;
        rb.velocity = iceVelocity;
    }


    #region KEYBOARD CONTROLS
    // Keyboard controls are handled here

    void HandleKeyboardInput()
    {
        HandleMovement();
        HandleJump();
    }

    void HandleMovement()
    {
        if(isGrappling)
            return;
        if (onSlope)
        {
            horizontalInput = 0f;
            animator.SetBool(ANIM_IS_WALKING, false);
            return;
        }

        if (isChargingJump && isOnIce)
        {
            return;
        }

        if (jumpForce == 0f && isGrounded && !isChargingJump)
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");
            Vector2 targetVelocity = new Vector2(horizontalInput * speed, rb.velocity.y);
            rb.velocity = Vector2.SmoothDamp(rb.velocity, targetVelocity, ref currentVelocity, movementSmoothing);
            animator.SetBool(ANIM_IS_WALKING, Mathf.Abs(horizontalInput) > 0.1f);
        }
        else
        {
            animator.SetBool(ANIM_IS_WALKING, false);
        }
    }


    void HandleJump()
    {
        if (isGrappling)
            return;

        if (onSlope)
        {
            if (isChargingJump)
            {
                CancelJumpCharge();
            }
            return;
        }

        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            animator.SetTrigger(ANIM_JUMP_START);
            animator.SetBool(ANIM_IS_WALKING, false);
            animator.SetBool(ANIM_HIT, false);
            isChargingJump = true;
            jumpForce = minJumpForce;


            storedHorizontalInput = Input.GetAxisRaw("Horizontal");


            if (!Mathf.Approximately(storedHorizontalInput, 0f))
            {
                bufferedHorizontalInput = storedHorizontalInput;
                inputBufferTimer = inputBufferDuration;
                float effectiveDirection = Mathf.Sign(storedHorizontalInput);
                if (effectiveDirection * direction < 0)
                {
                    transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
                    direction *= -1;
                }
            }
        }

        if (Input.GetButton("Jump") && isGrounded && isChargingJump)
        {
            jumpForce += jumpChargeRate * Time.deltaTime;

            float currentInput;

            currentInput = Input.GetAxisRaw("Horizontal");


            if (!Mathf.Approximately(currentInput, 0f))
            {
                bufferedHorizontalInput = currentInput;
                inputBufferTimer = inputBufferDuration;
                storedHorizontalInput = currentInput;
                if (currentInput * direction < 0)
                {
                    transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
                    direction *= -1;
                }
            }
            else
            {
                if (inputBufferTimer > 0f)
                {
                    inputBufferTimer -= Time.deltaTime;
                    storedHorizontalInput = bufferedHorizontalInput;
                }
                else
                {
                    storedHorizontalInput = 0f;
                }
            }

            if (rb != null && !isOnIce)
                rb.velocity = new Vector2(0f, rb.velocity.y);
            if (bounceMat != null)
            {
                float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
                bounceMat.bounciness = Mathf.Lerp(minBounce, maxBounce, r);
                playerCollider.sharedMaterial = bounceMat;
            }
            jumpForce = Mathf.Clamp(jumpForce, minJumpForce, maxJumpForce);
        }

        if ((Input.GetButtonUp("Jump") || jumpForce >= maxJumpForce) && isChargingJump)
        {
            isJumping = true;
            animator.SetTrigger(ANIM_JUMP);
            float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
            float verticalVelocity = Mathf.Lerp(minJumpForce * verticalJumpMultiplier, maxJumpForce * verticalJumpMultiplier, r);

            float horizontalVelocity;

            horizontalVelocity = storedHorizontalInput * ((r < 0.5f)
                ? Mathf.Lerp(0, baseHorizontalVelocity * horizontalJumpMultiplier, r / 0.5f)
                : baseHorizontalVelocity * horizontalJumpMultiplier);


            pendingJumpVelocity = new Vector2(horizontalVelocity, verticalVelocity);
            jumpPending = true;

            jumpForce = 0f;
            isChargingJump = false;
            arrowUp.SetActive(false);
            arrowLeft.SetActive(false);
            arrowRight.SetActive(false);
        }
    }
    #endregion

    #region UI
    // UI related methods

    private void UpdateJumpArrowUI()
    {
        float normalizedCharge = Mathf.InverseLerp(minJumpForce, maxJumpForce, jumpForce);
        float fillY = Mathf.Lerp(fillMinY, fillMaxY, normalizedCharge);
        Vector2 newAnchoredPos = new Vector2(0, fillY);

        arrowUp.SetActive(false);
        arrowLeft.SetActive(false);
        arrowRight.SetActive(false);

        if (isChargingJump)
        {
            if (Mathf.Abs(storedHorizontalInput) < 0.1f)
            {
                arrowUp.SetActive(true);
                fillUp.anchoredPosition = newAnchoredPos;
            }
            else if (storedHorizontalInput > 0)
            {
                arrowRight.SetActive(true);
                fillRight.anchoredPosition = newAnchoredPos;
            }
            else
            {
                arrowLeft.SetActive(true);
                fillLeft.anchoredPosition = newAnchoredPos;
            }
        }
    }

    void FlipSprite()
    {
        if (!isGrounded)
            return;

        float effectiveInput = isChargingJump ? storedHorizontalInput : horizontalInput;
        if (Mathf.Abs(effectiveInput) > 0.1f && effectiveInput * direction < 0)
        {
            transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
            direction *= -1;
        }

        if (canvasTransform != null)
        {
            canvasTransform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
        }
    }
    #endregion

    #region GROUND AND COLLISION DETECTION

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Slippery"))
        {
            isOnIce = true;
            justLandedOnIce = true;
        }
        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            transform.parent = collision.transform;
        }

        if (collision.gameObject.CompareTag("Slope"))
        {
            CancelJumpCharge();
        }

       // Debug.Log("Bounce collision detected - Playing hit animation");
        animator.SetBool(ANIM_HIT, true);
        animator.SetBool(ANIM_IS_WALKING, false);

        if (((1 << collision.gameObject.layer) & groundLayer) != 0 && !isOnIce && playerCollider.sharedMaterial != bounceMat)
        {
//            Debug.Log("Ground collision detected - Switching to normal material");
            SwitchToNormalMaterial();
            animator.SetBool(ANIM_HIT, false);
            return;
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        UnityEngine.Tilemaps.Tilemap tilemap = collision.gameObject.GetComponent<UnityEngine.Tilemaps.Tilemap>();

        if (collision.gameObject.CompareTag("Slope"))
        {

            CancelJumpCharge();
            onSlope = true;
            if (slopeMat != null && playerCollider.sharedMaterial != slopeMat)
            {
                playerCollider.sharedMaterial = slopeMat;
            }
            foreach (ContactPoint2D contact in collision.contacts)
            {
                Vector2 slopeTangent = new Vector2(contact.normal.y, -contact.normal.x);
                if (Vector2.Dot(slopeTangent, Physics2D.gravity) < 0)
                    slopeTangent = -slopeTangent;
                rb.AddForce(slopeTangent * slopeSlideForce, ForceMode2D.Force);
            }
            animator.ResetTrigger(ANIM_JUMP_START);
            return;
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            transform.parent = null;
        }

        if (collision.gameObject.CompareTag("Slippery"))
        {
            isOnIce = false;
            justLandedOnIce = false;
        }

        CancelJumpCharge();

    }


    private bool CheckGroundBelow()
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

    void CheckGrounded()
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

        if (isGrounded && !isChargingJump)
        {
            animator.ResetTrigger("CancelJumpCharge");
        }

        if (isGrounded && onSlope && isChargingJump)
        {
            CancelJumpCharge();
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

        if (isGrounded && !wasGrounded && !isOnIce)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            isJumping = false;
            CancelJumpCharge();
            SwitchToNormalMaterial();
            animator.SetBool(ANIM_HIT, false);
            if (bounceMat != null)
                bounceMat.bounciness = minBounce;

            storedHorizontalInput = 0f;
            bufferedHorizontalInput = 0f;
            inputBufferTimer = 0f;
        }

        animator.SetBool(ANIM_GROUNDED, isGrounded);
    }

    private void SwitchToNormalMaterial()
    {
        if (isOnIce) return;

        if (normalMat != null && playerCollider.sharedMaterial != normalMat)
        {
            playerCollider.sharedMaterial = normalMat;
//            Debug.Log("Switched to normal material");
        }
    }

    private void SwitchToBounceMaterial()
    {
        if (isOnIce) return;

        if (bounceMat != null && playerCollider.sharedMaterial != bounceMat)
        {
            playerCollider.sharedMaterial = bounceMat;
          //  Debug.Log("Switched to bounce material");
        }
    }
    #endregion

    #region MOBILE CONTROLS
    // All mobile controls are handled here

    void SetupButtonListeners()
    {
        if (leftButton != null)
        {
            EventTrigger leftTrigger = leftButton.gameObject.GetComponent<EventTrigger>();
            if (leftTrigger == null)
                leftTrigger = leftButton.gameObject.AddComponent<EventTrigger>();

            var pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pointerDown.callback.AddListener((data) => { isLeftPressed = true; });
            leftTrigger.triggers.Add(pointerDown);

            var pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pointerUp.callback.AddListener((data) => { isLeftPressed = false; });
            leftTrigger.triggers.Add(pointerUp);
        }

        if (rightButton != null)
        {
            EventTrigger rightTrigger = rightButton.gameObject.GetComponent<EventTrigger>();
            if (rightTrigger == null)
                rightTrigger = rightButton.gameObject.AddComponent<EventTrigger>();

            var pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pointerDown.callback.AddListener((data) => { isRightPressed = true; });
            rightTrigger.triggers.Add(pointerDown);

            var pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pointerUp.callback.AddListener((data) => { isRightPressed = false; });
            rightTrigger.triggers.Add(pointerUp);
        }

        if (jumpButton != null)
        {
            EventTrigger jumpTrigger = jumpButton.gameObject.GetComponent<EventTrigger>();
            if (jumpTrigger == null)
                jumpTrigger = jumpButton.gameObject.AddComponent<EventTrigger>();

            var pointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pointerDown.callback.AddListener((data) => { StartJumpCharge(); });
            jumpTrigger.triggers.Add(pointerDown);

            var pointerUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pointerUp.callback.AddListener((data) => { ExecuteJump(); });
            jumpTrigger.triggers.Add(pointerUp);
        }
    }

    void HandleButtonInput()
    {
        if (onSlope)
        {
            horizontalInput = 0f;
            animator.SetBool(ANIM_IS_WALKING, false);
        }
        else
        {
            horizontalInput = 0f;
            if (isLeftPressed) horizontalInput -= 1f;
            if (isRightPressed) horizontalInput += 1f;
        }

        if (jumpForce == 0f && isGrounded && !isChargingJump)
        {
            Vector2 targetVelocity = new Vector2(horizontalInput * speed, rb.velocity.y);
            rb.velocity = Vector2.SmoothDamp(rb.velocity, targetVelocity, ref currentVelocity, movementSmoothing);
            animator.SetBool(ANIM_IS_WALKING, Mathf.Abs(horizontalInput) > 0.1f);
        }
        else
        {
            animator.SetBool(ANIM_IS_WALKING, false);
        }

        if (isChargingJump && isGrounded)
        {
            if (onSlope)
                return;

            jumpForce += jumpChargeRate * Time.deltaTime;
            jumpForce = Mathf.Clamp(jumpForce, minJumpForce, maxJumpForce);

            if (!Mathf.Approximately(horizontalInput, 0f))
            {
                bufferedHorizontalInput = horizontalInput;
                inputBufferTimer = inputBufferDuration;
                storedHorizontalInput = horizontalInput;
                if (horizontalInput * direction < 0)
                {
                    transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, transform.localScale.z);
                    direction *= -1;
                }
            }
            else
            {
                if (inputBufferTimer > 0f)
                {
                    inputBufferTimer -= Time.deltaTime;
                    storedHorizontalInput = bufferedHorizontalInput;
                }
                else
                {
                    storedHorizontalInput = 0f;
                }
            }

            if (rb != null)
                rb.velocity = new Vector2(0f, rb.velocity.y);

            if (bounceMat != null)
            {
                float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
                bounceMat.bounciness = Mathf.Lerp(minBounce, maxBounce, r);
                playerCollider.sharedMaterial = bounceMat;
            }

            if (jumpForce >= maxJumpForce)
            {
                ExecuteJump();
            }
        }
    }

    void StartJumpCharge()
    {
        if (!isGrounded || onSlope)
            return;

        isChargingJump = true;
        isOnIce = false;
        jumpForce = minJumpForce;
        animator.SetTrigger(ANIM_JUMP_START);
        animator.SetBool(ANIM_IS_WALKING, false);
        animator.SetBool(ANIM_HIT, false);
        storedHorizontalInput = horizontalInput;

        if (!Mathf.Approximately(horizontalInput, 0f))
        {
            bufferedHorizontalInput = horizontalInput;
            inputBufferTimer = inputBufferDuration;
        }
    }

    private void CancelJumpCharge()
    {
        isChargingJump = false;
        jumpForce = 0f;
        arrowUp.SetActive(false);
        arrowLeft.SetActive(false);
        arrowRight.SetActive(false);
        animator.SetTrigger("CancelJumpCharge");
        animator.ResetTrigger(ANIM_JUMP_START);
    }


    void ExecuteJump()
    {
        if (!isChargingJump) return;

        isJumping = true;
        animator.SetTrigger(ANIM_JUMP);

        float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
        float verticalVelocity = Mathf.Lerp(minJumpForce * verticalJumpMultiplier, maxJumpForce * verticalJumpMultiplier, r);
        float horizontalVelocity = storedHorizontalInput * ((r < 0.5f)
            ? Mathf.Lerp(0, baseHorizontalVelocity * horizontalJumpMultiplier, r / 0.5f)
            : baseHorizontalVelocity * horizontalJumpMultiplier);

        pendingJumpVelocity = new Vector2(horizontalVelocity, verticalVelocity);
        jumpPending = true;

        storedHorizontalInput = 0f;
        bufferedHorizontalInput = 0f;
        inputBufferTimer = 0f;

        jumpForce = 0f;
        isChargingJump = false;
        arrowUp.SetActive(false);
        arrowLeft.SetActive(false);
        arrowRight.SetActive(false);
    }
    #endregion

    #region DEBUG VISUALIZATION
    // Debug and visualization using Gizmos.
    void OnDrawGizmos()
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

        bool showArc = (isGrounded && isChargingJump) || alwaysShowArcPreview;
        if (!showArc)
            return;

        float usedJumpForce = isChargingJump ? jumpForce : Mathf.Lerp(minJumpForce, maxJumpForce, previewChargeRatio);
        float previewHorizontalInput = horizontalInput;
        if (!isChargingJump && Mathf.Approximately(previewHorizontalInput, 0f))
            previewHorizontalInput = 1f;
        float initVelX = previewHorizontalInput * baseHorizontalVelocity * horizontalJumpMultiplier;
        float initVelY = usedJumpForce * verticalJumpMultiplier;
        float gravityScale = (rb != null) ? rb.gravityScale : 1f;
        float gravity = gravityScale * Physics2D.gravity.y;
        Vector3 start = transform.position;
        float landingY = start.y;
        if (playerCollider != null)
            landingY = start.y - playerCollider.bounds.extents.y;
        float a = 0.5f * gravity;
        float b = initVelY;
        float c = start.y - landingY;
        float flightTime = 0f;
        float discriminant = b * b - 4f * a * c;
        if (discriminant >= 0f)
        {
            float sqrtDisc = Mathf.Sqrt(discriminant);
            float t1 = (-b - sqrtDisc) / (2f * a);
            float t2 = (-b + sqrtDisc) / (2f * a);
            flightTime = (t1 > 0) ? t1 : t2;
        }
        Vector3 prev = start;
        for (int i = 1; i <= arcPoints; i++)
        {
            float t = (i / (float)arcPoints) * flightTime;
            Vector3 pos = start + new Vector3(initVelX * t, initVelY * t + 0.5f * gravity * t * t, 0);
            float colorRatio = i / (float)arcPoints;
            Gizmos.color = Color.Lerp(arcStartColor, arcEndColor, colorRatio);
            Gizmos.DrawLine(prev, pos);
            prev = pos;
        }
    }
    #endregion
}

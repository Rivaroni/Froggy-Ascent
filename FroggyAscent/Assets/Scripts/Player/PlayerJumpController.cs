/*
 * Player Controller Refactoring - Phase 1
 * 
 * This is the first step in our incremental refactoring process:
 * 1. Extract jumping functionality to a dedicated controller (PlayerJumpController)
 * 2. Modify the original PlayerController to use this new component
 * 
 * The PlayerJumpController handles:
 * - Jump charging logic
 * - Calculating jump vectors
 * - Jump UI visualization
 * - Jump animation triggers
 * - Both keyboard and mobile input related to jumping
 * 
 * Next steps will be to extract other functionality into specialized controllers.
 */

using UnityEngine;

public class PlayerJumpController : MonoBehaviour
{
    [Header("Jump Settings")]
    public float maxJumpForce = 20f;
    public float minJumpForce = 5f;
    public float jumpChargeRate = 15f;
    public float verticalJumpMultiplier = 0.8f;
    public float horizontalJumpMultiplier = 1f;
    public float baseHorizontalVelocity = 10f;
    public float minBounce = 0.1f;
    public float maxBounce = 1.0f;

    // Dependencies
    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private Animator animator;
    private Transform playerTransform;
    private PlayerController playerController; // Reference to the main controller
    
    // Jump state
    private bool isJumping = false;
    private bool isChargingJump = false;
    private float jumpForce = 0f;
    private float storedHorizontalInput = 0f;
    private Vector2 pendingJumpVelocity = Vector2.zero;
    private bool jumpPending = false;
    
    // Input buffer
    private float bufferedHorizontalInput = 0f;
    private float inputBufferTimer = 0f;
    public float inputBufferDuration = 0.2f;
    
    // Animation string constants
    private static readonly string ANIM_JUMP = "Jump";
    private static readonly string ANIM_JUMP_START = "JumpStart";
    private static readonly string ANIM_IS_WALKING = "IsWalking";
    private static readonly string ANIM_HIT = "Hit";
    
    // UI References for jump arrows
    public GameObject arrowUp;
    public GameObject arrowLeft;
    public GameObject arrowRight;
    public RectTransform fillUp;
    public RectTransform fillLeft;
    public RectTransform fillRight;
    public float fillMinY = -89f;
    public float fillMaxY = 0f;
    
    // Properties
    public bool IsChargingJump => isChargingJump;
    public bool IsJumping => isJumping;
    public float CurrentJumpForce => jumpForce;
    public bool JumpPending => jumpPending;
    public Vector2 PendingJumpVelocity => pendingJumpVelocity;
    public float StoredHorizontalInput => storedHorizontalInput;
    
    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        playerTransform = transform;
    }
    
    void Start()
    {
        // Initialize UI elements
        UpdateJumpArrowUI();
    }
    
    void Update()
    {
        if (isChargingJump)
        {
            UpdateJumpArrowUI();
        }
    }
    
    public void ResetJumpPending()
    {
        jumpPending = false;
    }
    
    public void HandleKeyboardJumpInput(bool isGrounded, bool onSlope, int direction, PhysicsMaterial2D bounceMat, bool isOnIce)
    {
        if (playerController.isGrappling)
            return;

        if (onSlope)
        {
            if (isChargingJump)
            {
                CancelJumpCharge();
            }
            return;
        }

        // Start jump charge
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            StartJumpCharge(direction);
        }
        
        // Charging jump
        if (Input.GetButton("Jump") && isGrounded && isChargingJump)
        {
            ChargeJump(direction, bounceMat, isOnIce);
        }
        
        // Release jump
        if ((Input.GetButtonUp("Jump") || jumpForce >= maxJumpForce) && isChargingJump)
        {
            ExecuteJump(bounceMat);
        }
    }
    
    public void StartJumpCharge(int direction)
    {
        if (!playerController.isGrounded || playerController.onSlope)
            return;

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
                playerTransform.localScale = new Vector3(-playerTransform.localScale.x, playerTransform.localScale.y, playerTransform.localScale.z);
                playerController.direction *= -1;
            }
        }
    }
    
    public void ChargeJump(int direction, PhysicsMaterial2D bounceMat, bool isOnIce)
    {
        jumpForce += jumpChargeRate * Time.deltaTime;

        float currentInput = Input.GetAxisRaw("Horizontal");

        if (!Mathf.Approximately(currentInput, 0f))
        {
            bufferedHorizontalInput = currentInput;
            inputBufferTimer = inputBufferDuration;
            storedHorizontalInput = currentInput;
            if (currentInput * direction < 0)
            {
                playerTransform.localScale = new Vector3(-playerTransform.localScale.x, playerTransform.localScale.y, playerTransform.localScale.z);
                playerController.direction *= -1;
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
    
    public void ExecuteJump(PhysicsMaterial2D bounceMat)
    {
        isJumping = true;
        animator.SetTrigger(ANIM_JUMP);
        
        float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
        float verticalVelocity = Mathf.Lerp(minJumpForce * verticalJumpMultiplier, maxJumpForce * verticalJumpMultiplier, r);

        float horizontalVelocity = storedHorizontalInput * ((r < 0.5f)
            ? Mathf.Lerp(0, baseHorizontalVelocity * horizontalJumpMultiplier, r / 0.5f)
            : baseHorizontalVelocity * horizontalJumpMultiplier);

        pendingJumpVelocity = new Vector2(horizontalVelocity, verticalVelocity);
        jumpPending = true;

        jumpForce = 0f;
        isChargingJump = false;
        
        // Hide arrows
        arrowUp.SetActive(false);
        arrowLeft.SetActive(false);
        arrowRight.SetActive(false);
    }
    
    public void CancelJumpCharge()
    {
        isChargingJump = false;
        jumpForce = 0f;
        arrowUp.SetActive(false);
        arrowLeft.SetActive(false);
        arrowRight.SetActive(false);
        animator.SetTrigger("CancelJumpCharge");
        animator.ResetTrigger(ANIM_JUMP_START);
    }
    
    public void ResetJumpState()
    {
        isJumping = false;
        CancelJumpCharge();
        
        storedHorizontalInput = 0f;
        bufferedHorizontalInput = 0f;
        inputBufferTimer = 0f;
        
        if (playerController.bounceMat != null)
            playerController.bounceMat.bounciness = minBounce;
    }
    
    public void HandleMobileJumpInput(bool isGrounded, bool onSlope, int direction, PhysicsMaterial2D bounceMat, float horizontalInput)
    {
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
                    playerTransform.localScale = new Vector3(-playerTransform.localScale.x, playerTransform.localScale.y, playerTransform.localScale.z);
                    playerController.direction *= -1;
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

            if (rb != null && !playerController.isOnIce)
                rb.velocity = new Vector2(0f, rb.velocity.y);

            if (bounceMat != null)
            {
                float r = Mathf.Clamp01((jumpForce - minJumpForce) / (maxJumpForce - minJumpForce));
                bounceMat.bounciness = Mathf.Lerp(minBounce, maxBounce, r);
                playerCollider.sharedMaterial = bounceMat;
            }

            if (jumpForce >= maxJumpForce)
            {
                ExecuteJump(bounceMat);
            }
        }
    }
    
    public void StartMobileJumpCharge(float horizontalInput)
    {
        if (!playerController.isGrounded || playerController.onSlope)
            return;

        isChargingJump = true;
        playerController.isOnIce = false;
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
}
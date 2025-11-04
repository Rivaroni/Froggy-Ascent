using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovementController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float speed = 5f;
    public float movementSmoothing = 0.05f;
    public float maxBounceHorizontalVelocity = 10f;
    public float maxFallSpeed = -20f;

    private Rigidbody2D rb;
    private Vector2 currentVelocity = Vector2.zero;
    private float horizontalInput;

    private bool isMovementEnabled = true;
    private bool isOnIce = false;
    private bool isChargingJump = false;
    private bool isGrounded = false;
    private bool onSlope = false;

    private PlayerAnimationController animationController;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animationController = FindObjectOfType<PlayerAnimationController>();
    }

    private void Start()
    {
        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    public void SetHorizontalInput(float input)
    {
        horizontalInput = input;
    }

    public float GetHorizontalInput()
    {
        return horizontalInput;
    }

    public void EnableMovement(bool enabled)
    {
        isMovementEnabled = enabled;
    }

    public void SetGroundedState(bool grounded)
    {
        isGrounded = grounded;
    }

    public void SetOnSlope(bool onSlope)
    {
        this.onSlope = onSlope;
    }

    public void SetOnIce(bool onIce)
    {
        isOnIce = onIce;
    }

    public void SetChargingJump(bool charging)
    {
        isChargingJump = charging;
    }

    public void Move()
    {
        if (!isMovementEnabled || onSlope)
        {
            horizontalInput = 0f;
            if (animationController != null)
                animationController.SetWalking(false);
            return;
        }

        if (isChargingJump && isOnIce)
        {
            return;
        }

        if (isChargingJump) 
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        if (isGrounded && !isChargingJump)
        {
            Vector2 targetVelocity = new Vector2(horizontalInput * speed, rb.velocity.y);
            rb.velocity = Vector2.SmoothDamp(rb.velocity, targetVelocity, ref currentVelocity, movementSmoothing);
            
            if (animationController != null)
                animationController.SetWalking(Mathf.Abs(horizontalInput) > 0.1f);
        }
        else
        {
            if (animationController != null)
                animationController.SetWalking(false);
        }
    }

    public void ClampFallSpeed()
    {
        if (rb.velocity.y < maxFallSpeed)
        {
            rb.velocity = new Vector2(rb.velocity.x, maxFallSpeed);
        }
    }

    public void ClampHorizontalVelocity()
    {
        rb.velocity = new Vector2(
            Mathf.Clamp(rb.velocity.x, -maxBounceHorizontalVelocity, maxBounceHorizontalVelocity), 
            rb.velocity.y);
    }

    public void SetVelocity(Vector2 velocity)
    {
        rb.velocity = velocity;
    }

    public Vector2 GetVelocity()
    {
        return rb.velocity;
    }

    public void Stop()
    {
        rb.velocity = new Vector2(0f, rb.velocity.y);
    }

    public Rigidbody2D GetRigidbody()
    {
        return rb;
    }
}
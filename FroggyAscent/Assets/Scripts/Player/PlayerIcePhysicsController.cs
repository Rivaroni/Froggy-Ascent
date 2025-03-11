using UnityEngine;

public class PlayerIcePhysicsController : MonoBehaviour
{
    [Header("Ice Physics Settings")]
    public float iceAcceleration = 2f;
    public float iceDeceleration = 0.2f;
    public float minIceDeceleration = 0.5f;
    public float maxIceDeceleration = 5f;
    public float maxIceSpeed = 12f;
    public float iceTurnControl = 0.3f;
    public float chargingDeceleration = 0.45f;

    private bool isOnIce = false;
    private bool wasOnIce = false;
    private bool justLandedOnIce = false;
    private Vector2 iceVelocity = Vector2.zero;

    private Rigidbody2D rb;
    private PlayerMovementController movementController;
    private PlayerJumpController jumpController;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movementController = GetComponent<PlayerMovementController>();
        jumpController = GetComponent<PlayerJumpController>();
    }

    private void FixedUpdate()
    {
        if (isOnIce)
        {
            HandleIcePhysics();
        }
        else if (wasOnIce)
        {
            rb.velocity = iceVelocity;
            iceVelocity = Vector2.zero;
        }

        wasOnIce = isOnIce;
    }


    public void SetOnIce(bool onIce, bool justLanded = true)
    {
        if (onIce && !isOnIce)
        {
            iceVelocity = rb.velocity;
            float initialMomentum = Mathf.Abs(rb.velocity.x);
            maxIceSpeed = Mathf.Max(maxIceSpeed, initialMomentum * 1.2f);
            justLandedOnIce = justLanded;
        }

        isOnIce = onIce;

        if (!onIce)
        {
            justLandedOnIce = false;
        }
    }

    public bool IsOnIce()
    {
        return isOnIce;
    }

    public void ResetIceVelocity()
    {
        iceVelocity = Vector2.zero;
        justLandedOnIce = false;
    }

    private void HandleIcePhysics()
    {
        float moveInput = movementController.GetHorizontalInput();

        if (!wasOnIce)
        {
            iceVelocity = rb.velocity;
            float initialMomentum = Mathf.Abs(rb.velocity.x);
            maxIceSpeed = Mathf.Max(maxIceSpeed, initialMomentum * 1.2f);
        }

        if (jumpController.IsChargingJump())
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

    public Vector2 GetIceVelocity()
    {
        return iceVelocity;
    }

    public void CompletelyDisableIcePhysics()
    {
        isOnIce = false;
        wasOnIce = false;
        justLandedOnIce = false;
        iceVelocity = Vector2.zero;

        Debug.Log("Ice physics forcefully and completely disabled for jump");
    }
}
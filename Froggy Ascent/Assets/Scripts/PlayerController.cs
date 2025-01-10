using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Horizontal movement speed when on the ground.")]
    [SerializeField] private float walkSpeed = 2f;

    [Header("Jump Settings")]
    [Tooltip("Minimum jump force (vertical) when lightly tapping jump.")]
    [SerializeField] private float minJumpForce = 5f;
    [Tooltip("Maximum jump force (vertical) when fully charged.")]
    [SerializeField] private float maxJumpForce = 15f;
    [Tooltip("How quickly the jump force charges per second of holding jump.")]
    [SerializeField] private float jumpChargeRate = 10f;

    [Tooltip("Extra horizontal speed applied during the jump.")]
    [SerializeField] private float jumpHorizontalSpeed = 2f;

    [Header("Ground Check")]
    [Tooltip("Reference to a point (e.g., an empty GameObject) at the player's feet.")]
    [SerializeField] private Transform groundCheck;
    [Tooltip("Radius for checking if player is on the ground.")]
    [SerializeField] private float groundCheckRadius = 0.1f;
    [Tooltip("Layer(s) considered as ground.")]
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private bool isGrounded;
    private float currentJumpForce; // How much vertical force we’ve charged
    private bool isChargingJump;
    private float moveInput;        // -1, 0, or 1 depending on A/D input

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        // 1. Check if we are on the ground
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        // 2. Handle horizontal movement (only while grounded, Jump King style)
        moveInput = 0f;
        if (isGrounded)
        {
            if (Input.GetKey(KeyCode.A))
                moveInput = -1f;
            else if (Input.GetKey(KeyCode.D))
                moveInput = 1f;
        }

        // Apply horizontal velocity if grounded; preserve vertical velocity
        rb.velocity = new Vector2(moveInput * walkSpeed, rb.velocity.y);

        // 3. Handle jump charging
        if (isGrounded)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                // Start charging the jump
                isChargingJump = true;
                currentJumpForce = minJumpForce;
            }
            else if (Input.GetKey(KeyCode.Space) && isChargingJump)
            {
                // Increase jump force while holding the button
                currentJumpForce += jumpChargeRate * Time.deltaTime;
                currentJumpForce = Mathf.Clamp(currentJumpForce, minJumpForce, maxJumpForce);
            }
            else if (Input.GetKeyUp(KeyCode.Space) && isChargingJump)
            {
                // Perform the jump when space is released

                // Horizontal velocity for the jump (keeps the same direction you had while on ground)
                float jumpHorizontal = moveInput * jumpHorizontalSpeed;

                // Set the new velocity combining horizontal + vertical jump
                rb.velocity = new Vector2(jumpHorizontal, currentJumpForce);

                isChargingJump = false;
            }
        }
        else
        {
            // If we're not on the ground, stop charging so it doesn't carry over.
            isChargingJump = false;
        }
    }

    /// <summary>
    /// Draws the ground check sphere in the Scene View and, if charging, a predicted jump arc.
    /// </summary>
    private void OnDrawGizmos()
    {
        if (groundCheck != null)
        {
            // Draw ground-check sphere
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        // If we're not playing or not charging, no arc to draw
        if (!Application.isPlaying || !isChargingJump) return;

        // We'll calculate a predictive arc for the jump if we released *now*.
        // 1. Starting position
        Vector2 startPos = transform.position;

        // 2. We assume that if we pressed jump right this moment:
        //    - Horizontal velocity = moveInput * jumpHorizontalSpeed
        //    - Vertical velocity   = currentJumpForce
        float initialVelX = moveInput * jumpHorizontalSpeed;
        float initialVelY = currentJumpForce;

        // 3. Gravity (downward). Since we’re using 2D physics, we can use:
        float gravity = Physics2D.gravity.y * rb.gravityScale;

        // 4. We'll discretely plot points for the arc (e.g., 20 segments)
        int segments = 20;
        float timeStep = 0.1f; // adjust for more/less detail
        Vector2 previousPoint = startPos;

        // 5. Draw line segments in the Scene View
        Gizmos.color = Color.red;
        for (int i = 1; i <= segments; i++)
        {
            float t = i * timeStep;

            // x(t) = x0 + vx * t
            float xPos = startPos.x + initialVelX * t;

            // y(t) = y0 + vy * t + 0.5 * g * t^2
            // Note that gravity is negative, so we add (0.5f * gravity * t^2) which is actually subtracting
            float yPos = startPos.y + (initialVelY * t) + (0.5f * gravity * t * t);

            Vector2 currentPoint = new Vector2(xPos, yPos);

            // Draw a line from the previous point to the current point
            Gizmos.DrawLine(previousPoint, currentPoint);
            previousPoint = currentPoint;
        }
    }
}

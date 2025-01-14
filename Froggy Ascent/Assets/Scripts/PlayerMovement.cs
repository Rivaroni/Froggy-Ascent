using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3f;
    public float maxJumpCharge = 20f;
    public float chargeRate = 10f;
    
    [Header("Short vs. Long Jump")]
    public float shortJumpHorizontal = 14f;
    public float shortJumpVertical   = 8f;
    public float longJumpHorizontal  = 4f;
    public float longJumpVertical    = 25f;

    [Header("Physics")]
    public LayerMask groundMask;
    public PhysicsMaterial2D normalMat;

    private Rigidbody2D rb;
    private float moveInput;
    private bool isGrounded;
    private bool isCharging;
    private float jumpValue;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.sharedMaterial = normalMat;
    }

    void Update()
    {
        isGrounded = Physics2D.OverlapBox(
            new Vector2(transform.position.x, transform.position.y - 0.5f), 
            new Vector2(0.9f, 0.4f), 
            0f, 
            groundMask
        );

        if (isGrounded && !isCharging)
        {
            moveInput = Input.GetAxisRaw("Horizontal");
            rb.velocity = new Vector2(moveInput * walkSpeed, rb.velocity.y);
        }

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            isCharging = true;
            jumpValue = 0f;
        }

        if (isCharging && Input.GetKey(KeyCode.Space))
        {
            jumpValue += chargeRate * Time.deltaTime;
            jumpValue = Mathf.Clamp(jumpValue, 0f, maxJumpCharge);
            if (jumpValue >= maxJumpCharge) Jump();
        }

        if (isCharging && Input.GetKeyUp(KeyCode.Space)) Jump();

        if (isGrounded && !isCharging) rb.sharedMaterial = normalMat;
    }

    void Jump()
    {
        float p = jumpValue / maxJumpCharge;
        float finalHoriz = Mathf.Lerp(shortJumpHorizontal, longJumpHorizontal, p);
        float finalVert  = Mathf.Lerp(shortJumpVertical, longJumpVertical, p);
        rb.velocity = new Vector2(finalHoriz * moveInput, finalVert);
        isCharging = false;
        jumpValue = 0f;
    }

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !isCharging || jumpValue <= 0f) return;

        Vector2 startPos = transform.position;
        float p = jumpValue / maxJumpCharge;
        float previewHoriz = Mathf.Lerp(shortJumpHorizontal, longJumpHorizontal, p);
        float previewVert  = Mathf.Lerp(shortJumpVertical, longJumpVertical, p);
        Vector2 initialVel = new Vector2(previewHoriz * moveInput, previewVert);
        Vector2 gravity = Physics2D.gravity * (rb ? rb.gravityScale : 1f);

        Gizmos.color = Color.red;
        int steps = 25;
        float dt = 0.1f;
        Vector2 prev = startPos;

        for (int i = 1; i <= steps; i++)
        {
            float t = i * dt;
            Vector2 next = startPos + initialVel * t + 0.5f * gravity * (t * t);
            Gizmos.DrawLine(prev, next);
            Gizmos.DrawSphere(next, 0.05f);
            prev = next;
        }
    }
}

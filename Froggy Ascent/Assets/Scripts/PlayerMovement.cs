using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour {
    public float speed;             // Movement speed
    public float jumpForce = 0.0f;    // Accumulated jump force

    public float rayLength;         // Length of the ground-check raycasts
    public LayerMask groundLayer;   // What counts as ground
    public Transform checkPointLeft, checkPointRight;  // Raycast origins
    public PhysicsMaterial2D bounceMat, normalMat;       // Materials for low/high friction

    private Rigidbody2D rb;
    private Animator anim;

    public bool grounded;           // Is the player on the ground?
    public bool preJump = false;    // Is the player holding jump to charge?

    private int direction = 1;      // 1 = facing right, -1 = facing left

    void Start() {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        jumpForce = 0.0f;           // Ensure jumpForce is zero at start.
        rb.sharedMaterial = normalMat; // Start with normal friction.
    }

    void FixedUpdate() {
        Flip();
        SetAnimatorValues();
        PlayerJump();
        CheckStatus();
        PlayerMove();
    }

    void PlayerMove() {
        // Only allow horizontal movement when not charging a jump.
        if (jumpForce == 0.0f && grounded) {
            float horizontal = Input.GetAxis("Horizontal");
            rb.velocity = new Vector2(speed * horizontal, rb.velocity.y);
        }
    }

    void Flip() {
        // Flip the sprite when horizontal input reverses.
        float horizontal = Input.GetAxis("Horizontal");
        if (horizontal * direction < 0) {
            Vector3 scale = transform.localScale;
            scale.x = -scale.x;
            transform.localScale = scale;
            direction *= -1;
        }
    }

    void PlayerJump() {
        // While jump button is held and grounded, accumulate jump force.
        if (Input.GetButton("Jump") && grounded) {
            jumpForce += 0.5f;
            // Removed the line resetting horizontal velocity.
            rb.sharedMaterial = bounceMat;
            preJump = true;
        } else {
            preJump = false;
        }

        // When conditions are met, fire the jump.
        // Either the player has charged enough while still holding Jump,
        // or the player released the button with some minimal force accumulated.
        if ((Input.GetButton("Jump") && grounded && jumpForce >= 20.0f) ||
            (!Input.GetButton("Jump") && jumpForce >= 0.1f)) {
            float tempX = Input.GetAxis("Horizontal") * speed;
            float tempY = jumpForce;
            rb.velocity = new Vector2(tempX, tempY);
            // A short delay to reset jumpForce.
            Invoke("ResetJump", 0.025f);
        }

        // Once falling, restore the normal friction material.
        if (rb.velocity.y <= -1)
            rb.sharedMaterial = normalMat;
    }

    void ResetJump() {
        jumpForce = 0.0f;
    }

    void CheckStatus() {
        // Cast two rays downward from the left and right checkpoints.
        RaycastHit2D leftHit = Physics2D.Raycast(checkPointLeft.position, Vector2.down, rayLength, groundLayer);
        RaycastHit2D rightHit = Physics2D.Raycast(checkPointRight.position, Vector2.down, rayLength, groundLayer);

        grounded = (leftHit || rightHit);

        // Optional: visualize the rays.
        SeeRays(leftHit, rightHit);
    }

    void SeeRays(RaycastHit2D leftHit, RaycastHit2D rightHit) {
        Color c1 = leftHit ? Color.green : Color.red;
        Color c2 = rightHit ? Color.green : Color.red;
        Debug.DrawRay(checkPointLeft.position, Vector2.down * rayLength, c1);
        Debug.DrawRay(checkPointRight.position, Vector2.down * rayLength, c2);
    }

    void SetAnimatorValues() {
        anim.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
        anim.SetFloat("vSpeed", rb.velocity.y);
        anim.SetBool("grounded", grounded);
        anim.SetBool("preJump", preJump);
    }
}

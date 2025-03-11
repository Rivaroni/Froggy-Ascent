using UnityEngine;

public class PlayerJumpArcVisualizer : MonoBehaviour
{
    [Header("Jump Arc Settings")]
    public int arcPoints = 30;
    public bool alwaysShowArcPreview = false;
    [Range(0f, 1f)]
    public float previewChargeRatio = 0.0f;
    public Color arcStartColor = Color.yellow;
    public Color arcEndColor = Color.red;
    
    private PlayerJumpController jumpController;
    private Rigidbody2D rb;
    private Collider2D playerCollider;
    
    private void Awake()
    {
        jumpController = GetComponent<PlayerJumpController>();
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
    }
    
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        
        bool isChargingJump = jumpController != null && jumpController.IsChargingJump();
        bool showArc = (isChargingJump && jumpController.IsGrounded()) || alwaysShowArcPreview;
        
        if (!showArc) return;
        
        float minJumpForce = jumpController.minJumpForce;
        float maxJumpForce = jumpController.maxJumpForce;
        float verticalJumpMultiplier = jumpController.verticalJumpMultiplier;
        float horizontalJumpMultiplier = jumpController.horizontalJumpMultiplier;
        float baseHorizontalVelocity = jumpController.baseHorizontalVelocity;
        
        float usedJumpForce = isChargingJump ? 
            jumpController.GetCurrentJumpForce() : 
            Mathf.Lerp(minJumpForce, maxJumpForce, previewChargeRatio);
        
        float previewHorizontalInput = rb.velocity.x;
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
            Vector3 pos = start + new Vector3(
                initVelX * t, 
                initVelY * t + 0.5f * gravity * t * t, 
                0);
            
            float colorRatio = i / (float)arcPoints;
            Gizmos.color = Color.Lerp(arcStartColor, arcEndColor, colorRatio);
            Gizmos.DrawLine(prev, pos);
            prev = pos;
        }
    }
}
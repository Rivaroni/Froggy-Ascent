using UnityEngine;

public class PlayerGrappleController : MonoBehaviour
{
    [Header("Grapple Settings")]
    public float minAngle = -45f;
    public float maxAngle = 45f;
    public float chargeRate = 90f; // degrees per second
    public float grappleSpeed = 15f;
    public float pullForce = 10f;
    public float maxGrappleDistance = 15f;
    
    private bool isChargingGrapple = false;
    private float currentAngle = 0f;
    private Vector2 grappleDirection;
    private bool isGrappleConnected = false;
    private Vector2 grapplePoint;
    
    private LineRenderer lineRenderer;
    private Rigidbody2D rb;
    
    private PlayerAnimationController animationController;
    private PlayerInputController inputController;
    
    public enum GrappleState
    {
        Idle,
        Charging,
        Shooting,
        Connected,
        Pulling,
        Retracting
    }
    
    private GrappleState currentState = GrappleState.Idle;
    

    public void StartCharging()
    {
        // Fire the grapple in the calculated direction
        // Check for hit using raycasts
        // If hit valid target, set to Connected state
    }
    
    public void ChargeGrapple(float horizontalInput)
    {
        if (currentState != GrappleState.Charging) return;
        
        // Update angle based on charge time
        // Update visuals to show trajectory
    }
    
    public void ShootGrapple()
    {
        // Fire the grapple in the calculated direction
        // Check for hit using raycasts
        // If hit valid target, set to Connected state
    }
    
    public void PullTowardsGrapple()
    {
        // Apply force to player towards grapple point
    }
    
    public void ReleaseGrapple()
    {
        // Reset grapple state
    }

    public GrappleState GetCurrentState()
    {
        return currentState;
    }
}
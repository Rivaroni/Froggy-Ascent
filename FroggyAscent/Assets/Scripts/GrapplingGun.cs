using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrapplingGun : MonoBehaviour
{
    [Header("Scripts Ref:")]
    public GrapplingHook grappleRope;

    [Header("Layers Settings:")]
    [SerializeField] private bool grappleToAll = false;
    [SerializeField] private LayerMask grappableLayers;

    [Header("Tag Settings:")]
    [SerializeField] private List<string> nonGrappableTags = new List<string>() { "Slope" };

    [Header("Transform Ref:")]
    public Transform gunHolder;
    public Transform gunPivot;
    public Transform firePoint;

    [Header("Physics Ref:")]
    public SpringJoint2D m_springJoint2D;
    public Rigidbody2D m_rigidbody;

    [Header("Distance Settings:")]
    [SerializeField] private bool hasMaxDistance = false;
    [SerializeField] public float maxDistnace = 20f;
    [SerializeField] private float minimumPlayerDistance = 1.5f; 
    [SerializeField] private float distancePullForce = 5f;
    
    [Header("Grapple Point Settings:")]
    [SerializeField] private float grapplePointRadius = 0.5f;
    [SerializeField] private Color grapplePointColor = new Color(1f, 0.5f, 0f, 0.5f);
    [SerializeField] private bool showGrapplePoint = true;

    [Header("Camera Bounds Settings:")]
    [SerializeField] private bool respectCameraBounds = true;
    [SerializeField] private float leftBoundOffset = 0f;
    [SerializeField] private float rightBoundOffset = 0f;

    private enum LaunchType
    {
        Transform_Launch,
        Physics_Launch
    }

    [Header("Launching:")]
    [SerializeField] private bool launchToPoint = true;
    [SerializeField] private LaunchType launchType = LaunchType.Physics_Launch;
    [SerializeField] private float launchSpeed = 0.8f;

    [Header("Dynamic Launch Speed:")]
    [SerializeField] private bool useDynamicLaunchSpeed = true;
    [SerializeField] private float minLaunchSpeed = 0.8f;
    [SerializeField] private float maxLaunchSpeed = 2.0f;
    [SerializeField] private float minLaunchDistance = 5f;
    [SerializeField] private float maxLaunchDistance = 15f;
    [SerializeField] private AnimationCurve launchSpeedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("No Launch To Point:")]
    [SerializeField] private bool autoConfigureDistance = false;
    [SerializeField] private float targetDistance = 3f;
    [SerializeField] private float targetFrequncy = 1f;

    [HideInInspector] public Vector2 grapplePoint;
    [HideInInspector] public Vector2 grappleDistanceVector;
    [HideInInspector] public bool validGrapple = false;
    [HideInInspector] public GameObject hitObject = null;
    
    [HideInInspector] public Transform attachedPlatform = null;
    [HideInInspector] public Vector2 localAttachPoint;
    [HideInInspector] public bool isAttachedToMovingPlatform = false;

    private float currentLaunchSpeed;
    private Vector2 adjustedGrapplePoint;
    
    // Track if minimumPlayerDistance was changed
    private float previousMinimumDistance;
    private bool distanceChanged = false;
    private float lastDistanceEnforceTime = 0f;

    // Camera bounds reference
    private CameraManager cameraManager;
    private float leftWorldBound;
    private float rightWorldBound;

    private void Start()
    {
        grappleRope.enabled = false;
        m_springJoint2D.enabled = false;
        currentLaunchSpeed = launchSpeed;
        previousMinimumDistance = minimumPlayerDistance;

        // Find the camera manager
        cameraManager = FindObjectOfType<CameraManager>();
        if (cameraManager != null)
        {
            // Get world bounds from camera manager
            leftWorldBound = cameraManager.GetLeftWorldBound() + leftBoundOffset;
            rightWorldBound = cameraManager.GetRightWorldBound() - rightBoundOffset;
        }
        else
        {
            Debug.LogWarning("CameraManager not found! Camera bounds will not be enforced.");
            respectCameraBounds = false;
        }
    }

    private void Update()
    {
        // Check if minimum distance changed since last frame
        if (previousMinimumDistance != minimumPlayerDistance)
        {
            previousMinimumDistance = minimumPlayerDistance;
            distanceChanged = true;
            UpdateMinimumDistance();
        }
        
        if (isAttachedToMovingPlatform && attachedPlatform != null)
        {
            UpdateGrapplePointPosition();
        }
        
        // Always enforce minimum distance when actively swinging
        if (m_springJoint2D && m_springJoint2D.enabled && validGrapple)
        {
            // Continually enforce minimum distance while swinging
            EnforceMinimumDistance();
        }

        if (launchToPoint && grappleRope.enabled && launchType == LaunchType.Transform_Launch)
        {
            Vector2 firePointDistance = firePoint.position - gunHolder.localPosition;
            Vector2 targetPos = grapplePoint - firePointDistance;
            gunHolder.position = Vector2.Lerp(gunHolder.position, targetPos, Time.deltaTime * currentLaunchSpeed);
        }
    }
    
    private void FixedUpdate()
    {
        // Use FixedUpdate for physics-based adjustments
        if (m_springJoint2D && m_springJoint2D.enabled && validGrapple)
        {
            // Actively pull the player to the minimum distance
            ApplyDistancePull();
        }
    }
    
    // This method actively pulls the player toward the minimum distance
    private void ApplyDistancePull()
    {
        if (!m_rigidbody || !m_springJoint2D.enabled) return;
        
        // Calculate current distance to grapple point
        float currentDistance = Vector2.Distance(transform.position, grapplePoint);
        
        // Calculate direction from player to grapple point
        Vector2 pullDirection = (grapplePoint - (Vector2)transform.position).normalized;
        
        // Calculate force based on distance difference
        float targetDistance = minimumPlayerDistance;
        float distanceDifference = currentDistance - targetDistance;
        
        // Only pull if we're not at the target distance
        // Apply a small deadzone to prevent oscillation
        float deadzone = 0.1f;
        
        if (Mathf.Abs(distanceDifference) > deadzone)
        {
            // If we're too close, push away
            if (distanceDifference < 0)
            {
                m_rigidbody.AddForce(-pullDirection * distancePullForce, ForceMode2D.Force);
            }
            // If we're too far and the distance was just changed, pull in
            else if (distanceDifference > 0 && (distanceChanged || Time.time - lastDistanceEnforceTime > 0.2f))
            {
                m_rigidbody.AddForce(pullDirection * distancePullForce, ForceMode2D.Force);
                lastDistanceEnforceTime = Time.time;
            }
        }
        else
        {
            // We're at the target distance, reset flag
            distanceChanged = false;
        }
    }
    
    // This method ensures the player stays at the minimum distance
    private void EnforceMinimumDistance()
    {
        if (m_springJoint2D && m_springJoint2D.enabled)
        {
            // Set the joint distance to the minimum distance
            // This makes it act as a hard constraint
            m_springJoint2D.distance = minimumPlayerDistance;
        }
    }
    
    // Called when minimumPlayerDistance changes in the inspector
    private void UpdateMinimumDistance()
    {
        if (validGrapple && m_springJoint2D && m_springJoint2D.enabled)
        {
            // Update the joint distance directly
            m_springJoint2D.distance = minimumPlayerDistance;
            
            // Force immediate pull to new distance
            distanceChanged = true;
            lastDistanceEnforceTime = 0f; // Reset timer to force immediate pull
        }
    }

    private void UpdateGrapplePointPosition()
    {
        // Get the current grapple point (respecting moving platforms)
        grapplePoint = (Vector2)attachedPlatform.TransformPoint(localAttachPoint);
        grappleDistanceVector = grapplePoint - (Vector2)gunPivot.position;
        
        if (m_springJoint2D && m_springJoint2D.enabled)
        {
            // Always keep the pivot at the exact grapple point
            m_springJoint2D.connectedAnchor = grapplePoint;
            
            // Set anchor to center of player
            m_springJoint2D.anchor = Vector2.zero;
            
            // Enforce minimum distance
            EnforceMinimumDistance();
        }
    }

    public void SetGrapplePoint(Vector2 direction)
    {
        RaycastHit2D hit;
        
        if (grapplePointRadius <= 0.05f)
        {
            hit = Physics2D.Raycast(firePoint.position, direction, maxDistnace, grappableLayers);
        }
        else
        {
            hit = Physics2D.CircleCast(firePoint.position, grapplePointRadius, direction, maxDistnace, grappableLayers);
        }
        
        hitObject = null;
        isAttachedToMovingPlatform = false;
        attachedPlatform = null;
        
        if (hit.collider != null && (((1 << hit.transform.gameObject.layer) & grappableLayers) != 0 || grappleToAll))
        {
            hitObject = hit.transform.gameObject;
            
            if (nonGrappableTags.Contains(hitObject.tag))
            {
                Debug.Log($"Cannot grapple to tag: {hitObject.tag}");
                grapplePoint = hit.point;
                validGrapple = false;
            }
            else
            {
                // Check if hit point is within camera horizontal bounds
                if (respectCameraBounds && !IsPointWithinCameraBounds(hit.point))
                {
                    Debug.Log("Grapple point outside camera bounds");
                    grapplePoint = hit.point; // We still set the point for visual feedback
                    validGrapple = false;
                }
                else
                {
                    validGrapple = true;
                    grapplePoint = hit.point;
                    
                    if (hitObject.CompareTag("MovingPlatform"))
                    {
                        isAttachedToMovingPlatform = true;
                        attachedPlatform = hitObject.transform;
                        localAttachPoint = attachedPlatform.InverseTransformPoint(hit.point);
                    }
                }
            }
        }
        else
        {
            SetInvalidGrapple(direction);
        }
        
        grappleDistanceVector = grapplePoint - (Vector2)gunPivot.position;
        grappleRope.enabled = true;
        
        // Calculate dynamic launch speed based on distance
        if (useDynamicLaunchSpeed && validGrapple)
        {
            float grappleDistance = grappleDistanceVector.magnitude;
            CalculateLaunchSpeed(grappleDistance);
        }
        else
        {
            currentLaunchSpeed = launchSpeed;
        }
    }

    // Check if a point is within the camera's horizontal bounds
    private bool IsPointWithinCameraBounds(Vector2 point)
    {
        // If camera manager not found or bounds respect is turned off, return true
        if (!respectCameraBounds || cameraManager == null)
            return true;

        // Update bounds in case they've changed
        leftWorldBound = cameraManager.GetLeftWorldBound() + leftBoundOffset;
        rightWorldBound = cameraManager.GetRightWorldBound() - rightBoundOffset;

        // Check if point is within horizontal bounds
        return point.x >= leftWorldBound && point.x <= rightWorldBound;
    }

    private void CalculateLaunchSpeed(float distance)
    {
        // Clamp the distance between min and max launch distance
        float clampedDistance = Mathf.Clamp(distance, minLaunchDistance, maxLaunchDistance);
        
        // Calculate normalized distance (0 to 1)
        float normalizedDistance = (clampedDistance - minLaunchDistance) / (maxLaunchDistance - minLaunchDistance);
        
        // Apply animation curve for more control
        float curveValue = launchSpeedCurve.Evaluate(normalizedDistance);
        
        // Calculate final launch speed
        currentLaunchSpeed = Mathf.Lerp(minLaunchSpeed, maxLaunchSpeed, curveValue);
    }

    private void SetInvalidGrapple(Vector2 direction)
    {
        validGrapple = false;
        
        // For visual feedback, clamp the invalid grapple point to camera bounds if enabled
        if (respectCameraBounds && cameraManager != null)
        {
            Vector2 potentialPoint = (Vector2)firePoint.position + direction * maxDistnace;
            
            // Clamp the point horizontally to camera bounds
            potentialPoint.x = Mathf.Clamp(potentialPoint.x, 
                                           cameraManager.GetLeftWorldBound() + leftBoundOffset,
                                           cameraManager.GetRightWorldBound() - rightBoundOffset);
            
            grapplePoint = potentialPoint;
        }
        else
        {
            grapplePoint = (Vector2)firePoint.position + direction * maxDistnace;
        }
    }

    public void Grapple()
    {
        if (validGrapple)
        {
            m_springJoint2D.autoConfigureDistance = false;
            
            if (!launchToPoint && !autoConfigureDistance)
            {
                m_springJoint2D.distance = targetDistance;
                m_springJoint2D.frequency = targetFrequncy;
            }
            
            if (!launchToPoint)
            {
                if (autoConfigureDistance)
                {
                    m_springJoint2D.autoConfigureDistance = true;
                    m_springJoint2D.frequency = 0;
                }
                
                m_springJoint2D.connectedAnchor = grapplePoint;
                m_springJoint2D.anchor = Vector2.zero;
                
                m_springJoint2D.distance = minimumPlayerDistance;
                
                m_springJoint2D.dampingRatio = 1.0f; 
                m_springJoint2D.frequency = 4.0f; 
                
                m_springJoint2D.enabled = true;
                
                distanceChanged = true;
            }
            else
            {
                switch (launchType)
                {
                    case LaunchType.Physics_Launch:
                        m_springJoint2D.connectedAnchor = grapplePoint;
                        m_springJoint2D.anchor = Vector2.zero; 
                        
                        m_springJoint2D.distance = minimumPlayerDistance;
                        
                        m_springJoint2D.dampingRatio = 1.0f;
                        
                        m_springJoint2D.frequency = currentLaunchSpeed;
                        m_springJoint2D.enabled = true;
                        
                        distanceChanged = true;
                        break;
                    case LaunchType.Transform_Launch:
                        m_rigidbody.gravityScale = 0;
                        m_rigidbody.velocity = Vector2.zero;
                        break;
                }
            }
        }
        else
        {
            StartCoroutine(RetractGrapple());
        }
    }

    IEnumerator RetractGrapple()
    {
        yield return new WaitForSeconds(0.35f);

        float retractDuration = 0.2f;
        float timer = 0f;
        Vector2 startPoint = grapplePoint;
        while (timer < retractDuration)
        {
            timer += Time.deltaTime;
            if (!isAttachedToMovingPlatform)
            {
                grapplePoint = Vector2.Lerp(startPoint, firePoint.position, timer / retractDuration);
            }
            yield return null;
        }
        
        isAttachedToMovingPlatform = false;
        attachedPlatform = null;
        grappleRope.enabled = false;
    }

    public void ReleaseGrapple()
    {
        isAttachedToMovingPlatform = false;
        attachedPlatform = null;
        grappleRope.enabled = false;
        
        if (m_springJoint2D)
        {
            m_springJoint2D.enabled = false;
        }
        
        currentLaunchSpeed = launchSpeed;
    }

    public void SetMinimumPlayerDistance(float distance)
    {
        minimumPlayerDistance = Mathf.Max(0, distance);
    }

    public float GetMinimumPlayerDistance()
    {
        return minimumPlayerDistance;
    }

    private void OnDrawGizmosSelected()
    {
        if (Application.isPlaying && validGrapple)
        {
            Gizmos.color = new Color(0, 1, 0, 0.3f);
            Gizmos.DrawWireSphere(transform.position, minimumPlayerDistance);
            
            Gizmos.color = Color.white;
            Gizmos.DrawLine(transform.position, grapplePoint);
        }
        
        if (firePoint != null)
        {
            if (hasMaxDistance)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(firePoint.position, maxDistnace);
            }
            
            if (showGrapplePoint && grapplePointRadius > 0.05f)
            {
                Gizmos.color = grapplePointColor;
                Gizmos.DrawSphere(firePoint.position, grapplePointRadius);
                
                if (hasMaxDistance)
                {
                    Gizmos.color = new Color(grapplePointColor.r, grapplePointColor.g, grapplePointColor.b, 0.3f);
                    Gizmos.DrawWireSphere(firePoint.position, maxDistnace + grapplePointRadius);
                }
            }
            
            if (useDynamicLaunchSpeed)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(firePoint.position, minLaunchDistance);
                
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(firePoint.position, maxLaunchDistance);
            }
        }
        
        if (validGrapple && Application.isPlaying)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(grapplePoint, 0.2f);
        }

        // Draw camera bounds if enabled
        if (respectCameraBounds && cameraManager != null)
        {
            float leftBound = cameraManager.GetLeftWorldBound() + leftBoundOffset;
            float rightBound = cameraManager.GetRightWorldBound() - rightBoundOffset;
            float yMin = transform.position.y - 10f;
            float yMax = transform.position.y + 10f;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(new Vector3(leftBound, yMin, 0), new Vector3(leftBound, yMax, 0));
            Gizmos.DrawLine(new Vector3(rightBound, yMin, 0), new Vector3(rightBound, yMax, 0));
        }
    }
    
    public float GetGrapplePointRadius()
    {
        return grapplePointRadius;
    }
    
    public void SetGrapplePointRadius(float radius)
    {
        grapplePointRadius = Mathf.Max(0f, radius);
    }
}
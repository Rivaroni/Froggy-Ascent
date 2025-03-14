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
    [SerializeField] private float stoppingDistance = 1.5f;
    
    [Header("Grapple Point Settings:")]
    [SerializeField] private float grapplePointRadius = 0.5f;
    [SerializeField] private Color grapplePointColor = new Color(1f, 0.5f, 0f, 0.5f);
    [SerializeField] private bool showGrapplePoint = true;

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
    private bool shouldApplyStoppingDistance = false;

    private void Start()
    {
        grappleRope.enabled = false;
        m_springJoint2D.enabled = false;
        currentLaunchSpeed = launchSpeed;
    }

    private void Update()
    {
        if (isAttachedToMovingPlatform && attachedPlatform != null)
        {
            UpdateGrapplePointPosition();
        }

        if (launchToPoint && grappleRope.enabled && launchType == LaunchType.Transform_Launch)
        {
            Vector2 firePointDistance = firePoint.position - gunHolder.localPosition;
            Vector2 targetPos;
            
            if (shouldApplyStoppingDistance)
            {
                targetPos = adjustedGrapplePoint - firePointDistance;
            }
            else
            {
                targetPos = grapplePoint - firePointDistance;
            }
            
            gunHolder.position = Vector2.Lerp(gunHolder.position, targetPos, Time.deltaTime * currentLaunchSpeed);
        }
    }

    private void UpdateGrapplePointPosition()
    {
        grapplePoint = (Vector2)attachedPlatform.TransformPoint(localAttachPoint);
        
        if (shouldApplyStoppingDistance)
        {
            // Recalculate the adjusted grapple point when the platform moves
            Vector2 direction = ((Vector2)gunHolder.position - grapplePoint).normalized;
            adjustedGrapplePoint = grapplePoint + direction * stoppingDistance;
        }
        
        grappleDistanceVector = grapplePoint - (Vector2)gunPivot.position;
        
        if (m_springJoint2D && m_springJoint2D.enabled)
        {
            if (shouldApplyStoppingDistance)
            {
                m_springJoint2D.connectedAnchor = adjustedGrapplePoint;
            }
            else
            {
                m_springJoint2D.connectedAnchor = grapplePoint;
            }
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
                shouldApplyStoppingDistance = false;
            }
            else
            {
                validGrapple = true;
                grapplePoint = hit.point;
                
                // Calculate adjusted grapple point with stopping distance
                direction = ((Vector2)gunHolder.position - grapplePoint).normalized;
                adjustedGrapplePoint = grapplePoint + direction * stoppingDistance;
                shouldApplyStoppingDistance = true;
                
                if (hitObject.CompareTag("MovingPlatform"))
                {
                    isAttachedToMovingPlatform = true;
                    attachedPlatform = hitObject.transform;
                    localAttachPoint = attachedPlatform.InverseTransformPoint(hit.point);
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
        grapplePoint = (Vector2)firePoint.position + direction * maxDistnace;
        shouldApplyStoppingDistance = false;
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
                
                if (shouldApplyStoppingDistance)
                {
                    m_springJoint2D.connectedAnchor = adjustedGrapplePoint;
                }
                else
                {
                    m_springJoint2D.connectedAnchor = grapplePoint;
                }
                
                m_springJoint2D.enabled = true;
            }
            else
            {
                switch (launchType)
                {
                    case LaunchType.Physics_Launch:
                        if (shouldApplyStoppingDistance)
                        {
                            m_springJoint2D.connectedAnchor = adjustedGrapplePoint;
                        }
                        else
                        {
                            m_springJoint2D.connectedAnchor = grapplePoint;
                        }
                        
                        Vector2 distanceVector = firePoint.position - gunHolder.position;
                        m_springJoint2D.distance = distanceVector.magnitude;
                        // Use the dynamic launch speed for spring frequency
                        m_springJoint2D.frequency = currentLaunchSpeed;
                        m_springJoint2D.enabled = true;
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
        shouldApplyStoppingDistance = false;
    }

    public void ReleaseGrapple()
    {
        isAttachedToMovingPlatform = false;
        attachedPlatform = null;
        grappleRope.enabled = false;
        shouldApplyStoppingDistance = false;
        
        if (m_springJoint2D)
        {
            m_springJoint2D.enabled = false;
        }
        
        // Reset current launch speed
        currentLaunchSpeed = launchSpeed;
    }

    public void SetStoppingDistance(float distance)
    {
        stoppingDistance = Mathf.Max(0, distance);
        
        // If there's an active grapple, update the adjusted grapple point
        if (validGrapple && shouldApplyStoppingDistance)
        {
            Vector2 direction = ((Vector2)gunHolder.position - grapplePoint).normalized;
            adjustedGrapplePoint = grapplePoint + direction * stoppingDistance;
            
            if (m_springJoint2D && m_springJoint2D.enabled)
            {
                m_springJoint2D.connectedAnchor = adjustedGrapplePoint;
            }
        }
    }

    public float GetStoppingDistance()
    {
        return stoppingDistance;
    }

    private void OnDrawGizmosSelected()
    {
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
            
            // Draw grapple distance ranges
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
            // Draw actual grapple point
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(grapplePoint, 0.2f);
            
            // Draw adjusted grapple point (with stopping distance)
            if (shouldApplyStoppingDistance)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(adjustedGrapplePoint, 0.15f);
                Gizmos.DrawLine(grapplePoint, adjustedGrapplePoint);
            }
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
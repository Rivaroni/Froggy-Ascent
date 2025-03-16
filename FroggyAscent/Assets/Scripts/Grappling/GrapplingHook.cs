using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrapplingHook : MonoBehaviour
{
    [Header("General Refernces:")]
    public GrapplingGun grapplingGun;
    public LineRenderer m_lineRenderer;

    [Header("Visual Settings")]
    public Texture2D tongueTexture;
    public float pixelSize = 0.1f;
    
    [Header("End Sprite")]
    public GameObject endSpritePrefab;
    private GameObject endSpriteInstance;

    [Header("General Settings:")]
    [SerializeField] private int percision = 40;
    [Range(0, 20)][SerializeField] private float straightenLineSpeed = 5;

    [Header("Rope Animation Settings:")]
    public AnimationCurve ropeAnimationCurve;
    [Range(0.01f, 4)][SerializeField] private float StartWaveSize = 2;
    float waveSize = 0;

    [Header("Rope Progression:")]
    public AnimationCurve ropeProgressionCurve;
    [SerializeField][Range(1, 50)] private float ropeProgressionSpeed = 1;

    float moveTime = 0;

    [HideInInspector] public bool isGrappling = true;

    bool strightLine = false;
    private Vector2 lastGrapplePoint;

    private void Start()
    {
        SetupTongueRenderer();
        
        if (endSpritePrefab != null && endSpriteInstance == null)
        {
            endSpriteInstance = Instantiate(endSpritePrefab, transform);
            endSpriteInstance.SetActive(false);
        }
    }

    private void SetupTongueRenderer()
    {
        if (m_lineRenderer != null)
        {
            m_lineRenderer.startWidth = 0.45f;
            m_lineRenderer.endWidth = 0.45f;
            m_lineRenderer.textureMode = LineTextureMode.Stretch;
            m_lineRenderer.material.mainTextureScale = new Vector2(1f, 1f);
            m_lineRenderer.startColor = Color.white;
            m_lineRenderer.endColor = Color.white;
        }
    }

    private void OnEnable()
    {
        moveTime = 0;
        m_lineRenderer.positionCount = percision;
        waveSize = StartWaveSize;
        strightLine = false;
        lastGrapplePoint = Vector2.zero;

        m_lineRenderer.material.mainTexture = tongueTexture;
        if (tongueTexture != null)
            tongueTexture.filterMode = FilterMode.Point;
        m_lineRenderer.textureMode = LineTextureMode.Stretch;
        m_lineRenderer.material.mainTextureScale = new Vector2(1f / pixelSize, 1f);

        LinePointsToFirePoint();
        m_lineRenderer.enabled = true;
        
        if (endSpriteInstance != null)
            endSpriteInstance.SetActive(true);
    }

    private void OnDisable()
    {
        m_lineRenderer.enabled = false;
        isGrappling = false;
        
        if (endSpriteInstance != null)
            endSpriteInstance.SetActive(false);
    }

    private void LinePointsToFirePoint()
    {
        for (int i = 0; i < percision; i++)
        {
            m_lineRenderer.SetPosition(i, grapplingGun.firePoint.position);
        }
    }

    private void Update()
    {
        moveTime += Time.deltaTime;

        if (strightLine && grapplingGun.isAttachedToMovingPlatform)
        {
            Vector2 currentGrapplePoint = grapplingGun.grapplePoint;
            if (Vector2.Distance(lastGrapplePoint, currentGrapplePoint) > 0.1f)
            {
                grapplingGun.grappleDistanceVector = currentGrapplePoint - (Vector2)grapplingGun.gunPivot.position;
            }
            lastGrapplePoint = currentGrapplePoint;
        }

        DrawRope();
        UpdateEndSprite();
    }
    
    private void UpdateEndSprite()
    {
        if (endSpriteInstance != null)
        {
            endSpriteInstance.SetActive(m_lineRenderer.enabled);
            
            if (strightLine)
            {
                endSpriteInstance.transform.position = grapplingGun.grapplePoint;
            }
            else
            {
                endSpriteInstance.transform.position = m_lineRenderer.GetPosition(percision - 1);
            }
        }
    }

    void DrawRope()
    {
        if (!strightLine)
        {
            float endPointDistance = Vector2.Distance(
                m_lineRenderer.GetPosition(percision - 1),
                grapplingGun.grapplePoint);

            if (endPointDistance < 0.5f)
            {
                strightLine = true;
                lastGrapplePoint = grapplingGun.grapplePoint;
            }
            else
            {
                DrawRopeWaves();
            }
        }
        else
        {
            if (!isGrappling)
            {
                grapplingGun.Grapple();
                isGrappling = true;
            }

            if (waveSize > 0)
            {
                waveSize -= Time.deltaTime * straightenLineSpeed;
                DrawRopeWaves();
            }
            else
            {
                waveSize = 0;
                if (m_lineRenderer.positionCount != 2) { m_lineRenderer.positionCount = 2; }
                DrawRopeNoWaves();
            }
        }
    }

    void DrawRopeWaves()
    {
        for (int i = 0; i < percision; i++)
        {
            float delta = (float)i / ((float)percision - 1f);
            Vector2 offset = Vector2.Perpendicular(grapplingGun.grappleDistanceVector).normalized * ropeAnimationCurve.Evaluate(delta) * waveSize;
            Vector2 targetPosition = Vector2.Lerp(grapplingGun.firePoint.position, grapplingGun.grapplePoint, delta) + offset;
            Vector2 currentPosition = Vector2.Lerp(grapplingGun.firePoint.position, targetPosition, ropeProgressionCurve.Evaluate(moveTime) * ropeProgressionSpeed);

            float pixelSize = 1f / 16f;
            currentPosition = new Vector2(
                Mathf.Floor(currentPosition.x / pixelSize) * pixelSize,
                Mathf.Floor(currentPosition.y / pixelSize) * pixelSize
            );

            m_lineRenderer.SetPosition(i, currentPosition);
        }
    }

    void DrawRopeNoWaves()
    {
        Vector3 start = SnapToPixelGrid(grapplingGun.firePoint.position);
        Vector3 end = SnapToPixelGrid(grapplingGun.grapplePoint);

        m_lineRenderer.SetPosition(0, start);
        m_lineRenderer.SetPosition(1, end);
    }

    Vector3 SnapToPixelGrid(Vector3 position)
    {
        float grid = 0.125f; 
        return new Vector3(
            Mathf.Round(position.x / grid) * grid,
            Mathf.Round(position.y / grid) * grid,
            position.z
        );
    }
}
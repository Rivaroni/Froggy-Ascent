using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class FlyMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float minWaitTime = 0.2f;
    [SerializeField] private float maxWaitTime = 1.5f;
    [SerializeField] private float erraticness = 0.5f;
    
    [Header("Boundary Settings")]
    [SerializeField] private Vector2 minBounds = new Vector2(-10f, -5f);
    [SerializeField] private Vector2 maxBounds = new Vector2(10f, 5f);
    
    [Header("FlySpa Settings")]
    [SerializeField] private Transform flySpa;
    [SerializeField] private float spaRadius = 3f;
    [SerializeField] private float leaveChance = 0.3f;
    [SerializeField] private float returnChance = 0.7f;
    
    [Header("Visual Settings")]
    [SerializeField] private float minScale = 0.9f;
    [SerializeField] private float maxScale = 1.1f;
    [SerializeField] private bool flipSpriteWhenChangingDirection = true;
    
    private bool isAtSpa = true;
    private bool isMoving = false;
    private Vector3 startScale;
    private Sequence currentSequence;
    private SpriteRenderer spriteRenderer;
    private int lastDirectionX = 1;

    void Start()
    {
        startScale = transform.localScale;
        spriteRenderer = GetComponent<SpriteRenderer>();
        
        float randomDelay = Random.Range(0f, 2f);
        StartCoroutine(StartMovementAfterDelay(randomDelay));
    }
    
    IEnumerator StartMovementAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        DecideNextMovement();
    }
    
    void DecideNextMovement()
    {
        if (isMoving) return;
        
        if (currentSequence != null)
        {
            currentSequence.Kill();
        }
        
        if (isAtSpa)
        {
            if (Random.value < leaveChance)
            {
                isAtSpa = false;
                MoveToRandomPoint();
            }
            else
            {
                MoveAroundSpa();
            }
        }
        else
        {
            if (Random.value < returnChance)
            {
                isAtSpa = true;
                MoveToSpa();
            }
            else
            {
                MoveToRandomPoint();
            }
        }
    }
    
    void MoveAroundSpa()
    {
        isMoving = true;
        
        Vector2 randomDirection = Random.insideUnitCircle * spaRadius;
        Vector3 targetPosition = flySpa.position + new Vector3(randomDirection.x, randomDirection.y, 0);
        
        currentSequence = DOTween.Sequence();
        
        int numPoints = Random.Range(3, 6);
        Vector3[] path = CreateErraticPath(transform.position, targetPosition, numPoints);
        
        float pathDuration = Vector2.Distance(transform.position, targetPosition) / moveSpeed;
        currentSequence.Append(transform.DOPath(path, pathDuration, PathType.CatmullRom).SetEase(Ease.Linear));
        
        AddScalingEffects(currentSequence, pathDuration);
        
        HandleSpriteFlipping(targetPosition);
        
        currentSequence.OnComplete(() => {
            isMoving = false;
            StartCoroutine(WaitBeforeNextMove());
        });
    }
    
    void MoveToRandomPoint()
    {
        isMoving = true;
        
        Vector3 targetPosition = new Vector3(
            Random.Range(minBounds.x, maxBounds.x),
            Random.Range(minBounds.y, maxBounds.y),
            0
        );
        
        float pathDuration = Vector2.Distance(transform.position, targetPosition) / moveSpeed;
        
        currentSequence = DOTween.Sequence();
        
        int numPoints = Random.Range(4, 8);
        Vector3[] path = CreateErraticPath(transform.position, targetPosition, numPoints);
        
        currentSequence.Append(transform.DOPath(path, pathDuration, PathType.CatmullRom).SetEase(Ease.Linear));
        
        AddScalingEffects(currentSequence, pathDuration);
        
        HandleSpriteFlipping(targetPosition);
        
        currentSequence.OnComplete(() => {
            isMoving = false;
            StartCoroutine(WaitBeforeNextMove());
        });
    }
    
    void MoveToSpa()
    {
        isMoving = true;
        
        Vector2 randomOffset = Random.insideUnitCircle * (spaRadius * 0.5f);
        Vector3 targetPosition = flySpa.position + new Vector3(randomOffset.x, randomOffset.y, 0);
        
        float pathDuration = Vector2.Distance(transform.position, targetPosition) / moveSpeed;
        
        currentSequence = DOTween.Sequence();
        
        int numPoints = Random.Range(2, 4);
        Vector3[] path = CreateErraticPath(transform.position, targetPosition, numPoints, erraticness * 0.5f);
        
        currentSequence.Append(transform.DOPath(path, pathDuration, PathType.CatmullRom).SetEase(Ease.Linear));
        
        AddScalingEffects(currentSequence, pathDuration);
        
        HandleSpriteFlipping(targetPosition);
        
        currentSequence.OnComplete(() => {
            isMoving = false;
            StartCoroutine(WaitBeforeNextMove());
        });
    }
    
    Vector3[] CreateErraticPath(Vector3 start, Vector3 end, int numPoints, float erraticMultiplier = 1f)
    {
        Vector3[] path = new Vector3[numPoints];
        path[0] = start;
        path[numPoints - 1] = end;
        
        float distance = Vector3.Distance(start, end);
        float maxDeviation = distance * erraticness * erraticMultiplier;
        
        for (int i = 1; i < numPoints - 1; i++)
        {
            float t = (float)i / (numPoints - 1);
            Vector3 directPoint = Vector3.Lerp(start, end, t);
            
            float deviationAmount = maxDeviation * (1f - Mathf.Abs(2f * t - 1f)); 
            Vector2 deviation = Random.insideUnitCircle * deviationAmount;
            
            path[i] = directPoint + new Vector3(deviation.x, deviation.y, 0);
        }
        
        return path;
    }
    
    void AddScalingEffects(Sequence sequence, float duration)
    {
        int numScaleChanges = Mathf.CeilToInt(duration / 0.3f); 
        
        for (int i = 0; i < numScaleChanges; i++)
        {
            float t = (float)i / numScaleChanges;
            float scaleDuration = duration / numScaleChanges;
            
            float targetScale = Random.Range(minScale, maxScale);
            Vector3 scaleVector = startScale * targetScale;
            
            sequence.Insert(t * duration, transform.DOScale(scaleVector, scaleDuration).SetEase(Ease.InOutQuad));
        }
        
        sequence.Insert(duration * 0.9f, transform.DOScale(startScale, duration * 0.1f));
    }
    
    void HandleSpriteFlipping(Vector3 targetPosition)
    {
        if (!flipSpriteWhenChangingDirection || spriteRenderer == null) return;
        
        int directionX = targetPosition.x > transform.position.x ? 1 : -1;
        
        if (directionX != lastDirectionX)
        {
            spriteRenderer.flipX = (directionX == -1);
            lastDirectionX = directionX;
        }
    }
    
    IEnumerator WaitBeforeNextMove()
    {
        float waitTime = Random.Range(minWaitTime, maxWaitTime);
        yield return new WaitForSeconds(waitTime);
        DecideNextMovement();
    }
    
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3(
            (minBounds.x + maxBounds.x) * 0.5f,
            (minBounds.y + maxBounds.y) * 0.5f,
            0
        );
        Vector3 size = new Vector3(
            maxBounds.x - minBounds.x,
            maxBounds.y - minBounds.y,
            0.1f
        );
        Gizmos.DrawWireCube(center, size);
        
        if (flySpa != null)
        {
            Gizmos.color = Color.cyan;
            DrawWireCircle(flySpa.position, spaRadius);
        }
    }
    
    void DrawWireCircle(Vector3 position, float radius)
    {
        int segments = 36;
        float angle = 0f;
        Vector3 lastPoint = position + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
        
        for (int i = 0; i <= segments; i++)
        {
            angle = i * 2 * Mathf.PI / segments;
            Vector3 point = position + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
            Gizmos.DrawLine(lastPoint, point);
            lastPoint = point;
        }
    }
}
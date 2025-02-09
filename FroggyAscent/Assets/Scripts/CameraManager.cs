using UnityEngine;
using Cinemachine;

public class CameraManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CinemachineVirtualCamera virtualCamera;
    [SerializeField] private Transform player;

    [Header("Camera Settings")]
    [SerializeField] private float segmentHeight = 31f;
    
    [Header("Horizontal Bounds")]
    [SerializeField] private bool enforceHorizontalBounds = true;
    [SerializeField] private float horizontalBoundsPadding = 0.5f;
    
    private Camera mainCam;
    private float cameraHalfHeight;
    private float cameraHalfWidth;
    private Vector3 currentCameraPosition;

    private void Start()
    {
        mainCam = Camera.main;
        if (mainCam == null)
        {
            Debug.LogError("Main Camera not found!");
            enabled = false;
            return;
        }

        if (virtualCamera == null)
        {
            Debug.LogError("Virtual Camera not assigned!");
            enabled = false;
            return;
        }

        cameraHalfHeight = mainCam.orthographicSize;
        cameraHalfWidth = cameraHalfHeight * mainCam.aspect;
        currentCameraPosition = virtualCamera.transform.position;
    }

    private void Update()
    {
        if (player == null) return;

        HandleVerticalCameraSnapping();
        
        if (enforceHorizontalBounds)
        {
            EnforceHorizontalBounds();
        }
    }

    private void HandleVerticalCameraSnapping()
    {
        currentCameraPosition = virtualCamera.transform.position;
        
        float topBoundary = currentCameraPosition.y + cameraHalfHeight;
        float bottomBoundary = currentCameraPosition.y - cameraHalfHeight;

        #if UNITY_EDITOR
        DrawDebugBounds(topBoundary, bottomBoundary);
        #endif

        if (player.position.y > topBoundary)
        {
            virtualCamera.transform.position = new Vector3(
                currentCameraPosition.x,
                currentCameraPosition.y + segmentHeight,
                currentCameraPosition.z
            );
        }
        else if (player.position.y < bottomBoundary)
        {
            virtualCamera.transform.position = new Vector3(
                currentCameraPosition.x,
                currentCameraPosition.y - segmentHeight,
                currentCameraPosition.z
            );
        }
    }

    private void EnforceHorizontalBounds()
    {
        float leftBound = currentCameraPosition.x - cameraHalfWidth + horizontalBoundsPadding;
        float rightBound = currentCameraPosition.x + cameraHalfWidth - horizontalBoundsPadding;
        
        Vector3 playerPos = player.position;
        float clampedX = Mathf.Clamp(playerPos.x, leftBound, rightBound);
        
        if (playerPos.x != clampedX)
        {
            player.position = new Vector3(clampedX, playerPos.y, playerPos.z);
        }
    }

    #if UNITY_EDITOR
    private void DrawDebugBounds(float topBoundary, float bottomBoundary)
    {
        // Vertical bounds
        Debug.DrawLine(new Vector3(-10f, topBoundary, 0), new Vector3(10f, topBoundary, 0), Color.green);
        Debug.DrawLine(new Vector3(-10f, bottomBoundary, 0), new Vector3(10f, bottomBoundary, 0), Color.red);

        // Horizontal bounds (if enabled)
        if (enforceHorizontalBounds)
        {
            float leftBound = currentCameraPosition.x - cameraHalfWidth + horizontalBoundsPadding;
            float rightBound = currentCameraPosition.x + cameraHalfWidth - horizontalBoundsPadding;
            
            Debug.DrawLine(
                new Vector3(leftBound, topBoundary, 0),
                new Vector3(leftBound, bottomBoundary, 0),
                Color.magenta
            );
            Debug.DrawLine(
                new Vector3(rightBound, topBoundary, 0),
                new Vector3(rightBound, bottomBoundary, 0),
                Color.magenta
            );
        }
    }
    #endif
}
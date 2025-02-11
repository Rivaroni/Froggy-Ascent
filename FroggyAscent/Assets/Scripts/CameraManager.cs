using UnityEngine;
using Cinemachine;

public class CameraManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CinemachineVirtualCamera virtualCamera;
    [SerializeField] private Transform player;

    [Header("Camera Settings")]
    [SerializeField] private float segmentHeight = 31f;
    [SerializeField] private float uiBottomPadding = 2f; // Height of the UI control area
    
    [Header("Vertical Bounds")]
    [SerializeField] private float topBoundOffset = 0f;
    [SerializeField] private float bottomBoundOffset = 0f;
    
    [Header("Horizontal Bounds")]
    [SerializeField] private bool enforceHorizontalBounds = true;
    [SerializeField] private float horizontalBoundsPadding = 0.5f;
    
    private Camera mainCam;
    private float cameraHalfHeight;
    private float cameraHalfWidth;
    private Vector3 currentCameraPosition;
    private float effectiveViewHeight; // Height of the gameplay area excluding UI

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

        // Calculate the effective view height (excluding UI padding)
        cameraHalfHeight = mainCam.orthographicSize;
        effectiveViewHeight = cameraHalfHeight * 2;
        
        cameraHalfWidth = cameraHalfHeight * mainCam.aspect;
        
        // Adjust initial camera position to account for UI padding
        Vector3 initialPos = virtualCamera.transform.position;
        initialPos.y += uiBottomPadding;
        virtualCamera.transform.position = initialPos;
        currentCameraPosition = initialPos;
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
        
        // Adjust boundaries to account for UI padding
        float topBoundary = currentCameraPosition.y + cameraHalfHeight + topBoundOffset;
        float bottomBoundary = (currentCameraPosition.y - cameraHalfHeight + uiBottomPadding) + bottomBoundOffset;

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
        
        // UI padding boundary
        Debug.DrawLine(
            new Vector3(-10f, bottomBoundary - uiBottomPadding, 0),
            new Vector3(10f, bottomBoundary - uiBottomPadding, 0),
            Color.yellow
        );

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
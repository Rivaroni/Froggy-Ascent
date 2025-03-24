using UnityEngine;
using Cinemachine;

public class CameraManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CinemachineVirtualCamera virtualCamera;
    [SerializeField] private Transform player;

    [Header("Camera Settings")]
    [SerializeField] private float segmentHeight = 31f;
    [SerializeField] private float uiBottomPadding = 2f;
    
    [Header("Vertical Bounds")]
    [SerializeField] private float topBoundOffset = 0f;
    [SerializeField] private float bottomBoundOffset = 0f;
    
    [Header("Fixed World Bounds")]
    [SerializeField] private bool enforceHorizontalBounds = true;
    [SerializeField] private float leftWorldBound = -10f;
    [SerializeField] private float rightWorldBound = 10f;
    
    [Header("Editor Controls")]
    [SerializeField] private float editorCameraOffset = 31f;
    [SerializeField] private int editorLevelsToMove = 1;
    
    private Camera mainCam;
    private float cameraHalfHeight;
    private float cameraHalfWidth;
    private Vector3 currentCameraPosition;
    private float effectiveViewHeight;
    private Vector3 originalCameraPosition;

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
        effectiveViewHeight = cameraHalfHeight * 2;
        cameraHalfWidth = cameraHalfHeight * mainCam.aspect;
        
        Vector3 initialPos = virtualCamera.transform.position;
        initialPos.y += uiBottomPadding;
        virtualCamera.transform.position = initialPos;
        currentCameraPosition = initialPos;
        originalCameraPosition = initialPos;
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
        Vector3 playerPos = player.position;
        float clampedX = Mathf.Clamp(playerPos.x, leftWorldBound, rightWorldBound);
        
        if (playerPos.x != clampedX)
        {
            player.position = new Vector3(clampedX, playerPos.y, playerPos.z);
        }
    }

    public float GetLeftWorldBound()
    {
        return leftWorldBound;
    }

    public float GetRightWorldBound()
    {
        return rightWorldBound;
    }

    public Bounds GetCameraViewBounds()
    {
        if (mainCam == null)
            mainCam = Camera.main;
            
        if (mainCam == null)
            return new Bounds(Vector3.zero, Vector3.one);
            
        float height = 2f * mainCam.orthographicSize;
        float width = height * mainCam.aspect;
        
        Vector3 center = mainCam.transform.position;
        
        center.y += uiBottomPadding / 2f;
        height -= uiBottomPadding;
        
        return new Bounds(center, new Vector3(width, height, 1f));
    }

    #if UNITY_EDITOR
    
    public void MoveCameraUp()
    {
        if (virtualCamera != null)
        {
            Vector3 position = virtualCamera.transform.position;
            for (int i = 0; i < editorLevelsToMove; i++)
            {
                position.y += editorCameraOffset;
            }
            virtualCamera.transform.position = position;
        }
    }
    
    public void MoveCameraDown()
    {
        if (virtualCamera != null)
        {
            Vector3 position = virtualCamera.transform.position;
            for (int i = 0; i < editorLevelsToMove; i++)
            {
                position.y -= editorCameraOffset;
            }
            virtualCamera.transform.position = position;
        }
    }
    
    public void ResetCameraPosition()
    {
        if (virtualCamera != null)
        {
            virtualCamera.transform.position = new Vector3(0,-8.5f,0);
        }
    }

    private void DrawDebugBounds(float topBoundary, float bottomBoundary)
    {
        Debug.DrawLine(new Vector3(leftWorldBound, topBoundary, 0), new Vector3(rightWorldBound, topBoundary, 0), Color.green);
        Debug.DrawLine(new Vector3(leftWorldBound, bottomBoundary, 0), new Vector3(rightWorldBound, bottomBoundary, 0), Color.red);
        
        Debug.DrawLine(
            new Vector3(leftWorldBound, bottomBoundary - uiBottomPadding, 0),
            new Vector3(rightWorldBound, bottomBoundary - uiBottomPadding, 0),
            Color.yellow
        );

        if (enforceHorizontalBounds)
        {
            Debug.DrawLine(
                new Vector3(leftWorldBound, topBoundary, 0),
                new Vector3(leftWorldBound, bottomBoundary, 0),
                Color.magenta
            );
            Debug.DrawLine(
                new Vector3(rightWorldBound, topBoundary, 0),
                new Vector3(rightWorldBound, bottomBoundary, 0),
                Color.magenta
            );
        }
    }
    #endif
}
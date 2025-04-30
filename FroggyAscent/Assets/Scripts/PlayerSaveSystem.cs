using UnityEngine;
using UnityEngine.Tilemaps;
using System.IO;

[RequireComponent(typeof(PlayerController))]
public class PlayerSaveSystem : MonoBehaviour
{
    [Header("Save Settings")]
    public bool snapToTileCenter = true;
    public float stableGroundTime = 0.5f;

    [Header("Checkpoint Settings")]
    public Transform[] checkpoints;
    public int defaultCheckpointIndex = 0;

    [Header("Last Safe Position")]
    public bool enableQuickTeleport = true;
    public KeyCode teleportKey = KeyCode.Q;
    public float jumpCooldownBeforeSave = 0.5f;
    public Color safePositionGizmoColor = Color.green;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private PlayerController playerController;
    private PlayerCollisionController collisionController;
    private PlayerJumpController jumpController;
    private PlayerGrappleController grappleController;
    private Rigidbody2D rb;
    private Tilemap[] groundTilemaps;

    private Vector3 lastSafePosition;
    private Vector3 lastJumpPosition;
    private float groundedTimer = 0f;
    private float jumpLandedTimer = 0f;
    private bool hasSavedPosition = false;
    private bool hasJumpPosition = false;
    private bool wasGrounded = false;
    private bool wasStable = false;
    private bool wasJumping = false;
    private bool hasJumped = false;
    private int furthestCheckpointReached = 0;

    private string saveFilePath;
    private SaveData saveData = new SaveData();

    [Header("Area Music")]
    public string[] checkpointAreaMusic;
    private int currentMusicArea = -1;

    [System.Serializable]
    private class SaveData
    {
        public float positionX;
        public float positionY;
        public bool hasData = false;
        public int checkpoint = 0;
    }

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        collisionController = GetComponent<PlayerCollisionController>();
        jumpController = GetComponent<PlayerJumpController>();
        grappleController = GetComponent<PlayerGrappleController>();
        rb = GetComponent<Rigidbody2D>();

        groundTilemaps = FindObjectsOfType<Tilemap>();

        saveFilePath = Path.Combine(Application.persistentDataPath, "playerSave.json");
        
        LoadSaveData();
    }

    private void Start()
    {
        if (saveData.hasData)
        {
            lastSafePosition = new Vector3(saveData.positionX, saveData.positionY, 0);
            lastJumpPosition = lastSafePosition;
            hasSavedPosition = true;
            hasJumpPosition = true;
            furthestCheckpointReached = saveData.checkpoint;
            
            transform.position = lastSafePosition;
            
            if (showDebugInfo)
                Debug.Log($"Loaded position: {lastSafePosition}, Checkpoint: {furthestCheckpointReached}");
        }
        else if (checkpoints != null && checkpoints.Length > 0)
        {
            int index = Mathf.Clamp(defaultCheckpointIndex, 0, checkpoints.Length - 1);
            transform.position = checkpoints[index].position;
            
            lastJumpPosition = checkpoints[index].position;
            hasJumpPosition = true;
            
            if (showDebugInfo)
                Debug.Log($"No save data - using default checkpoint at {checkpoints[index].position}");
        }
    }

    private void Update()
    {
        if (enableQuickTeleport && Input.GetKeyDown(teleportKey) && hasJumpPosition)
        {
            TeleportToJumpPosition();
        }

        CheckPlayerGroundState();
        CheckJumpState();
        CheckCheckpoints();
    }

    private void CheckJumpState()
    {
        if (jumpController == null) return;

        bool isJumping = jumpController.IsJumping() || jumpController.IsChargingJump();
        
        if (isJumping && !wasJumping && collisionController.IsGrounded())
        {
            StoreJumpPosition();
            hasJumped = true;
        }
        
        wasJumping = isJumping;
    }

    private void StoreJumpPosition()
    {
        if (collisionController == null || !collisionController.IsGrounded()) return;
        
        Vector3 currentPosition = transform.position;
        
        if (snapToTileCenter && groundTilemaps != null && groundTilemaps.Length > 0)
        {
            Tilemap currentTilemap = GetCurrentTilemap(currentPosition);
            
            if (currentTilemap != null)
            {
                Vector3Int cellPosition = currentTilemap.WorldToCell(currentPosition);
                Vector3 cellCenterPosition = currentTilemap.GetCellCenterWorld(cellPosition);
                currentPosition = new Vector3(cellCenterPosition.x, cellCenterPosition.y, currentPosition.z);
            }
        }

        lastJumpPosition = currentPosition;
        hasJumpPosition = true;
        
        if (showDebugInfo)
            Debug.Log($"Stored jump position: {lastJumpPosition}");
    }

    private void CheckCheckpoints()
    {
        if (checkpoints == null || checkpoints.Length == 0) return;

        Transform nearestCheckpoint = null;
        float nearestDistance = float.MaxValue;
        int nearestIndex = 0;
        
        for (int i = 0; i < checkpoints.Length; i++)
        {
            if (checkpoints[i] == null) continue;
            
            float distance = Vector3.Distance(transform.position, checkpoints[i].position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestCheckpoint = checkpoints[i];
                nearestIndex = i;
            }
        }
        
        if (nearestIndex != currentMusicArea && checkpointAreaMusic != null && 
            nearestIndex < checkpointAreaMusic.Length && !string.IsNullOrEmpty(checkpointAreaMusic[nearestIndex]))
        {
            currentMusicArea = nearestIndex;
            AudioManager.Instance.PlayMusic(checkpointAreaMusic[nearestIndex], 0.1f);
            
            if (showDebugInfo)
                Debug.Log($"Changed area music to: {checkpointAreaMusic[nearestIndex]} for checkpoint {nearestIndex}");
        }
        
        if (furthestCheckpointReached > 0)
        {
            Vector3 currentCheckpoint = checkpoints[furthestCheckpointReached].position;
            
            if (transform.position.y < currentCheckpoint.y - 5f)
            {
                furthestCheckpointReached--;
                saveData.checkpoint = furthestCheckpointReached;
                SaveToFile();
                
                if (showDebugInfo)
                    Debug.Log($"Player fell below checkpoint - reverted to checkpoint {furthestCheckpointReached}");
            }
        }
        
        for (int i = 0; i < checkpoints.Length; i++)
        {
            if (checkpoints[i] == null) continue;
            
            if (i <= furthestCheckpointReached) continue;
            
            float horizontalDist = Mathf.Abs(transform.position.x - checkpoints[i].position.x);
            
            if (horizontalDist < 3f && transform.position.y >= checkpoints[i].position.y)
            {
                furthestCheckpointReached = i;
                saveData.checkpoint = furthestCheckpointReached;
                
                Vector3 checkpointPos = checkpoints[i].position;
                lastJumpPosition = checkpointPos;
                hasJumpPosition = true;
                
                SaveToFile();
                
                if (showDebugInfo)
                    Debug.Log($"Reached new checkpoint {i} at height {checkpoints[i].position.y}");
                
                break;
            }
        }
    }

    private void CheckPlayerGroundState()
    {
        if (collisionController == null) return;

        bool isGrounded = collisionController.IsGrounded();
        bool isMoving = rb.velocity.sqrMagnitude > 0.1f;
        bool isOnSlope = collisionController.IsOnSlope();
        bool isOnIce = collisionController.IsOnIce();
        
        bool isJumping = false;
        if (jumpController != null)
            isJumping = jumpController.IsJumping() || jumpController.IsChargingJump();
            
        bool isGrappling = false;
        if (grappleController != null)
            isGrappling = grappleController.GetCurrentState() != PlayerGrappleController.GrappleState.Idle;

        bool isStable = isGrounded && !isOnSlope && !isOnIce && !isJumping && !isGrappling && !isMoving;

        bool justLanded = isGrounded && !wasGrounded && hasJumped;
        
        if (justLanded)
        {
            jumpLandedTimer = 0f;
            
            if (showDebugInfo)
                Debug.Log("Just landed from a jump");
        }
        
        if (isGrounded && hasJumped && !isJumping)
        {
            jumpLandedTimer += Time.deltaTime;
            
            if (jumpLandedTimer >= jumpCooldownBeforeSave && isStable)
            {
                if (showDebugInfo)
                    Debug.Log("Successful landing after jump - updating safe positions");
                
                SaveCurrentPosition();
                hasJumped = false;
            }
        }
        
        if (isGrounded && !wasGrounded)
        {
            groundedTimer = 0f;
        }
        else if (isStable && !hasJumped)
        {
            groundedTimer += Time.deltaTime;
            
            if (groundedTimer >= stableGroundTime && !wasStable)
            {
                SaveCurrentPosition();
            }
        }
        else
        {
            groundedTimer = 0f;
        }

        wasGrounded = isGrounded;
        wasStable = isStable;
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            if (collisionController != null && collisionController.IsGrounded())
            {
                SaveCurrentPosition(false);
                if (showDebugInfo)
                    Debug.Log("App paused while grounded - saving position");
            }
            else if (checkpoints != null && checkpoints.Length > 0 && furthestCheckpointReached >= 0)
            {
                int index = Mathf.Clamp(furthestCheckpointReached, 0, checkpoints.Length - 1);
                Vector3 checkpointPos = checkpoints[index].position;
                
                saveData.positionX = checkpointPos.x;
                saveData.positionY = checkpointPos.y;
                saveData.hasData = true;
                SaveToFile();
                
                if (showDebugInfo)
                    Debug.Log($"App paused while not grounded - saving checkpoint {furthestCheckpointReached}");
            }
        }
    }

    private void OnApplicationQuit()
    {
        if (collisionController != null && collisionController.IsGrounded())
        {
            SaveCurrentPosition(false);
            if (showDebugInfo)
                Debug.Log("App quit while grounded - saving position");
        }
        else if (checkpoints != null && checkpoints.Length > 0 && furthestCheckpointReached >= 0)
        {
            int index = Mathf.Clamp(furthestCheckpointReached, 0, checkpoints.Length - 1);
            Vector3 checkpointPos = checkpoints[index].position;
            
            saveData.positionX = checkpointPos.x;
            saveData.positionY = checkpointPos.y;
            saveData.hasData = true;
            SaveToFile();
            
            if (showDebugInfo)
                Debug.Log($"App quit while not grounded - saving checkpoint {furthestCheckpointReached}");
        }
    }

    private void SaveCurrentPosition(bool snapToGrid = true)
    {
        Vector3 currentPosition = transform.position;
        
        if (snapToGrid && snapToTileCenter && groundTilemaps != null && groundTilemaps.Length > 0)
        {
            Tilemap currentTilemap = GetCurrentTilemap(currentPosition);
            
            if (currentTilemap != null)
            {
                Vector3Int cellPosition = currentTilemap.WorldToCell(currentPosition);
                Vector3 cellCenterPosition = currentTilemap.GetCellCenterWorld(cellPosition);
                currentPosition = new Vector3(cellCenterPosition.x, cellCenterPosition.y, currentPosition.z);
            }
        }

        lastSafePosition = currentPosition;
        hasSavedPosition = true;
        
        saveData.positionX = lastSafePosition.x;
        saveData.positionY = lastSafePosition.y;
        saveData.hasData = true;
        SaveToFile();
        
        if (showDebugInfo)
            Debug.Log($"Saved current position: {lastSafePosition}");
    }

    private void TeleportToJumpPosition()
    {
        if (!hasJumpPosition) return;
        
        if (rb != null)
            rb.velocity = Vector2.zero;
        
        if (jumpController != null && jumpController.IsChargingJump())
            jumpController.CancelJumpCharge();
        
        if (grappleController != null && grappleController.GetCurrentState() != PlayerGrappleController.GrappleState.Idle)
            grappleController.ReleaseGrapple();
        
        transform.position = lastJumpPosition;
        
        if (showDebugInfo)
            Debug.Log($"Teleported to jump position: {lastJumpPosition}");
    }

    private void TeleportToSafePosition()
    {
        if (!hasSavedPosition) return;
        
        if (rb != null)
            rb.velocity = Vector2.zero;
        
        if (jumpController != null && jumpController.IsChargingJump())
            jumpController.CancelJumpCharge();
        
        if (grappleController != null && grappleController.GetCurrentState() != PlayerGrappleController.GrappleState.Idle)
            grappleController.ReleaseGrapple();
        
        transform.position = lastSafePosition;
        
        if (showDebugInfo)
            Debug.Log($"Teleported to safe position: {lastSafePosition}");
    }

    private void SaveToFile()
    {
        try
        {
            string jsonData = JsonUtility.ToJson(saveData);
            File.WriteAllText(saveFilePath, jsonData);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error saving player data: {e.Message}");
        }
    }

    private void LoadSaveData()
    {
        try
        {
            if (File.Exists(saveFilePath))
            {
                string jsonData = File.ReadAllText(saveFilePath);
                saveData = JsonUtility.FromJson<SaveData>(jsonData);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error loading player data: {e.Message}");
        }
    }

    private Tilemap GetCurrentTilemap(Vector3 position)
    {
        foreach (Tilemap tilemap in groundTilemaps)
        {
            if (!tilemap.gameObject.activeInHierarchy) continue;
            
            Vector3Int cellPosition = tilemap.WorldToCell(position);
            if (tilemap.HasTile(cellPosition))
                return tilemap;
        }
        
        foreach (Tilemap tilemap in groundTilemaps)
        {
            if (tilemap.gameObject.activeInHierarchy)
                return tilemap;
        }
        
        return null;
    }

    public void ManualSavePosition() 
    { 
        SaveCurrentPosition();
        lastJumpPosition = lastSafePosition;
        hasJumpPosition = true;
    }

    public void SaveToNearestCheckpoint()
{
    if (checkpoints == null || checkpoints.Length == 0) return;
    
    Transform nearestCheckpoint = null;
    float nearestDistance = float.MaxValue;
    int nearestIndex = 0;
    
    for (int i = 0; i < checkpoints.Length; i++)
    {
        if (checkpoints[i] == null) continue;
        
        float distance = Vector3.Distance(transform.position, checkpoints[i].position);
        if (distance < nearestDistance)
        {
            nearestDistance = distance;
            nearestCheckpoint = checkpoints[i];
            nearestIndex = i;
        }
    }
    
    if (nearestCheckpoint != null)
    {
        Vector3 checkpointPos = nearestCheckpoint.position;
        saveData.positionX = checkpointPos.x;
        saveData.positionY = checkpointPos.y;
        saveData.hasData = true;
        saveData.checkpoint = nearestIndex;
        
        SaveToFile();
        
        if (showDebugInfo)
            Debug.Log($"Saved to nearest checkpoint: {nearestIndex} at position {checkpointPos}");
    }
}
    
    public void ManualLoadPosition() => TeleportToSafePosition();
    
    public void TeleportToLastJumpPosition() => TeleportToJumpPosition();
    
    public void ClearSaveData()
    {
        saveData = new SaveData();
        hasSavedPosition = false;
        hasJumpPosition = false;
        furthestCheckpointReached = 0;
        
        try
        {
            if (File.Exists(saveFilePath))
                File.Delete(saveFilePath);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error deleting save file: {e.Message}");
        }
    }
    
    public Vector3 GetLastJumpPosition() => lastJumpPosition;
    
    public void RewindToLastJumpPosition()
    {
        if (!hasJumpPosition) return;
        
        if (showDebugInfo)
            Debug.Log("Rewind powerup activated!");
            
        TeleportToJumpPosition();
    }

    private void OnDrawGizmos()
    {
        if (hasSavedPosition)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(lastSafePosition, 0.5f);
        }
        
        if (hasJumpPosition)
        {
            Gizmos.color = safePositionGizmoColor;
            Gizmos.DrawWireSphere(lastJumpPosition, 0.7f);
            Gizmos.DrawIcon(lastJumpPosition, "checkpoint.png", true);
        }
    }
}
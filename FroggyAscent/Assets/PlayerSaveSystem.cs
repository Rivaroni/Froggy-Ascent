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

    [Header("Debug")]
    public KeyCode teleportKey = KeyCode.Q;
    public bool showDebugInfo = false;
    public Color gizmoColor = Color.green;

    private PlayerController playerController;
    private PlayerCollisionController collisionController;
    private Rigidbody2D rb;
    private Tilemap[] groundTilemaps;

    private Vector3 lastSafePosition;
    private float groundedTimer = 0f;
    private bool hasSavedPosition = false;
    private bool wasGrounded = false;
    private bool wasStable = false;
    private int furthestCheckpointReached = 0;

    private string saveFilePath;
    private SaveData saveData = new SaveData();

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
            hasSavedPosition = true;
            furthestCheckpointReached = saveData.checkpoint;
            
            transform.position = lastSafePosition;
            
            if (showDebugInfo)
                Debug.Log($"Loaded position: {lastSafePosition}, Checkpoint: {furthestCheckpointReached}");
        }
        else if (checkpoints != null && checkpoints.Length > 0)
        {
            int index = Mathf.Clamp(defaultCheckpointIndex, 0, checkpoints.Length - 1);
            transform.position = checkpoints[index].position;
            
            if (showDebugInfo)
                Debug.Log($"No save data - using default checkpoint at {checkpoints[index].position}");
        }
    }

    private void Update()
    {
        if (showDebugInfo && Input.GetKeyDown(teleportKey) && hasSavedPosition)
        {
            TeleportToSafePosition();
        }

        CheckPlayerGroundState();
        CheckCheckpoints();
    }

    private void CheckCheckpoints()
    {
        if (checkpoints == null || checkpoints.Length == 0) return;
        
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
        bool isMoving = rb.velocity.magnitude > 0.1f;
        bool isOnSlope = collisionController.IsOnSlope();
        bool isOnIce = collisionController.IsOnIce();
        bool isJumping = false;
        
        PlayerJumpController jumpController = GetComponent<PlayerJumpController>();
        if (jumpController != null)
            isJumping = jumpController.IsJumping() || jumpController.IsChargingJump();

        bool isStable = isGrounded && !isOnSlope && !isOnIce && !isJumping && !isMoving;

        if (isGrounded && !wasGrounded)
        {
            groundedTimer = 0f;
        }
        else if (isStable)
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
    }

    private void TeleportToSafePosition()
    {
        if (!hasSavedPosition) return;
        
        if (rb != null)
            rb.velocity = Vector2.zero;
        
        PlayerJumpController jumpController = GetComponent<PlayerJumpController>();
        PlayerGrappleController grappleController = GetComponent<PlayerGrappleController>();
        
        if (jumpController != null && jumpController.IsChargingJump())
            jumpController.CancelJumpCharge();
        
        if (grappleController != null && grappleController.GetCurrentState() != null && 
            grappleController.GetCurrentState().ToString() != "Idle")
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

    public void ManualSavePosition() => SaveCurrentPosition();
    public void ManualLoadPosition() => TeleportToSafePosition();
    public void ClearSaveData()
    {
        saveData = new SaveData();
        hasSavedPosition = false;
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

    private void OnDrawGizmos()
    {
        if (hasSavedPosition)
        {
            Gizmos.color = gizmoColor;
            Gizmos.DrawWireSphere(lastSafePosition, 0.5f);
        }
    }
}
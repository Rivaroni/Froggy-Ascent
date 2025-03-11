using UnityEngine;

public class PlayerModeController : MonoBehaviour
{
    public enum PlayerMode
    {
        Jump,
        Grapple
    }
    
    private PlayerMode currentMode = PlayerMode.Jump;
    
    public PlayerJumpController jumpController;
    public PlayerGrappleController grappleController;

    public void Awake()
    {
        jumpController = GetComponent<PlayerJumpController>();
        grappleController = GetComponent<PlayerGrappleController>();
    }

    public void ToggleMode()
    {
        if (currentMode == PlayerMode.Jump)
        {
            currentMode = PlayerMode.Grapple;
            jumpController.enabled = false;
            grappleController.enabled = true;
            Debug.Log("Switched to Grapple Mode");
        }
        else
        {
            currentMode = PlayerMode.Jump;
            jumpController.enabled = true;
            grappleController.enabled = false;
            Debug.Log("Switched to Jump Mode"); 
        }
    }
    
    public PlayerMode GetCurrentMode()
    {
        return currentMode;
    }
}
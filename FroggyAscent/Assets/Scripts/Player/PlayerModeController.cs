using UnityEngine;
using UnityEngine.UI;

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
    public PlayerCollisionController collisionController;

    public RawImage backgroundImage;
    public Color normalBGColor;
    public Color grappleBGColor;

    public GameObject jumpModeIcon;
    public GameObject grappleModeIcon;

    private void Awake()
    {
        jumpController = GetComponent<PlayerJumpController>();
        grappleController = GetComponent<PlayerGrappleController>();
        collisionController = GetComponent<PlayerCollisionController>();
    }

    public bool ToggleMode()
    {
        if (!collisionController.IsGrounded())
        {
            Debug.Log("Cannot switch modes while not grounded!");
            return false;
        }
        
        if (jumpController.IsJumping() || jumpController.IsChargingJump())
        {
            Debug.Log("Cannot switch modes while jumping or charging a jump!");
            return false;
        }
        
        if (grappleController.GetCurrentState() != PlayerGrappleController.GrappleState.Idle)
        {
            Debug.Log("Cannot switch modes while using grappling hook!");
            return false;
        }
        
        if (currentMode == PlayerMode.Jump)
        {
            currentMode = PlayerMode.Grapple;
            grappleModeIcon.SetActive(false);
            jumpModeIcon.SetActive(true);
            backgroundImage.color = grappleBGColor;
            int direction = jumpController.GetDirection();
            grappleController.SetDirection(direction);
            
            jumpController.enabled = false;
            grappleController.enabled = true;
            Debug.Log("Switched to Grapple Mode");
        }
        else
        {
            currentMode = PlayerMode.Jump;
            jumpModeIcon.SetActive(false);
            grappleModeIcon.SetActive(true);
            backgroundImage.color = normalBGColor;
            
            int direction = grappleController.GetDirection();
            jumpController.SetDirection(direction);
            
            jumpController.enabled = true;
            grappleController.enabled = false;
            Debug.Log("Switched to Jump Mode"); 
        }
        
        return true;
    }
    
    public PlayerMode GetCurrentMode()
    {
        return currentMode;
    }
}
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum ButtonType
    {
        Left,
        Right,
        Jump
    }
    
    public ButtonType buttonType;
    public MenuSelectionManager menuManager;
    
    public Image buttonImage;
    public Color normalColor = Color.white;
    public Color pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    
    [Header("Debug")]
    public bool debugMode = false;
    
    private bool isPressed = false;
    private bool actionExecuted = false;
    
    private void Awake()
    {
        if (menuManager == null)
        {
            menuManager = FindObjectOfType<MenuSelectionManager>();
            
            if (menuManager == null)
                Debug.LogError("No MenuSelectionManager found in the scene!");
        }
        
        if (buttonImage != null)
        {
            buttonImage.color = normalColor;
        }
    }
    
    public void OnPointerDown(PointerEventData eventData)
    {
        if (debugMode)
            Debug.Log(gameObject.name + ": Pointer down");
            
        isPressed = true;
        actionExecuted = false;
        
        if (buttonImage != null)
        {
            buttonImage.color = pressedColor;
        }
        
        ExecuteAction();
    }
    
    public void OnPointerUp(PointerEventData eventData)
    {
        if (debugMode)
            Debug.Log(gameObject.name + ": Pointer up");
            
        isPressed = false;
        
        if (buttonImage != null)
        {
            buttonImage.color = normalColor;
        }
    }
    
    public void OnButtonClick()
    {
        if (debugMode)
            Debug.Log(gameObject.name + ": Button clicked");
            
        if (!actionExecuted)
        {
            ExecuteAction();
        }
    }
    
    private void ExecuteAction()
    {
        if (menuManager == null)
        {
            Debug.LogError("No MenuSelectionManager assigned to button!");
            return;
        }
        
        // Check if the MenuSelectionManager is active in the scene
        if (!menuManager.gameObject.activeInHierarchy)
        {
            if (debugMode)
                Debug.Log(gameObject.name + ": Menu manager is not active, ignoring action");
            return;
        }
        
        // Check if the MenuSelectionManager script is enabled
        if (!menuManager.enabled)
        {
            if (debugMode)
                Debug.Log(gameObject.name + ": Menu manager script is disabled, ignoring action");
            return;
        }
        
        if (actionExecuted)
        {
            if (debugMode)
                Debug.Log(gameObject.name + ": Action already executed, ignoring");
            return;
        }
        
        actionExecuted = true;
        
        if (debugMode)
            Debug.Log(gameObject.name + ": Executing " + buttonType + " action");
            
        switch (buttonType)
        {
            case ButtonType.Left:
                menuManager.NavigateUp();
                break;
                
            case ButtonType.Right:
                menuManager.NavigateDown();
                break;
                
            case ButtonType.Jump:
                menuManager.SelectCurrentItem();
                break;
        }
    }
    
    private void OnDisable()
    {
        isPressed = false;
        actionExecuted = false;
        
        if (buttonImage != null)
        {
            buttonImage.color = normalColor;
        }
    }
    
    public void ResetButton()
    {
        isPressed = false;
        actionExecuted = false;
        
        if (buttonImage != null)
        {
            buttonImage.color = normalColor;
        }
        
        if (debugMode)
            Debug.Log(gameObject.name + ": Button state reset");
    }
}
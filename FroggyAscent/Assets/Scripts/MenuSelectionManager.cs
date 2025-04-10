using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class MenuSelectionManager : MonoBehaviour
{
    [System.Serializable]
    public class MenuButton
    {
        public GameObject menuItem;
        public TMP_Text menuText;
        public GameObject leftArrow;
        public GameObject rightArrow;
        public Color normalColor = Color.white;
        public Color highlightedColor = Color.yellow;
        
        [HideInInspector] public Vector3 originalScale;
        [HideInInspector] public Vector3 originalPosition;
    }

    [Header("Menu Settings")]
    public List<MenuButton> menuButtons = new List<MenuButton>();
    
    [Header("Audio Settings")]
    public AudioSource selectionSound;
    public AudioSource confirmSound;
    
    [Header("Debug")]
    public bool enableLogging = true;

    private int currentSelectedIndex = 0;
    private bool isNavigating = false;
    private Coroutine navigationResetCoroutine;

    void Awake()
    {
        foreach (MenuButton button in menuButtons)
        {
            if (button.menuItem != null)
            {
                button.originalScale = button.menuItem.transform.localScale;
                button.originalPosition = button.menuItem.transform.localPosition;
            }
        }
    }

    void Start()
    {
        foreach (MenuButton button in menuButtons)
        {
            button.originalScale = button.menuItem.transform.localScale;
            button.originalPosition = button.menuItem.transform.localPosition;
            
            if (button.menuText != null)
            {
                Color textColor = button.normalColor;
                textColor.a = button.menuText.color.a;
                button.menuText.color = textColor;
                
                if (enableLogging)
                    Debug.Log($"Set initial color for {button.menuItem.name}, alpha: {button.menuText.color.a}");
            }
            
            if (button.leftArrow != null)
                button.leftArrow.SetActive(false);
                
            if (button.rightArrow != null)
                button.rightArrow.SetActive(false);
        }
        
        Debug.Log("Menu has " + menuButtons.Count + " items configured.");
        
        UpdateSelection();
    }

    public void NavigateUp()
    {
        if (navigationResetCoroutine != null)
        {
            StopCoroutine(navigationResetCoroutine);
        }

        if (isNavigating)
        {
            if (enableLogging)
                Debug.Log("NavigateUp blocked - already navigating");
            return;
        }
            
        isNavigating = true;
        
        if (enableLogging)
            Debug.Log("NavigateUp called, current index: " + currentSelectedIndex);
        
        ResetButtonState(menuButtons[currentSelectedIndex]);
        
        currentSelectedIndex--;
        if (currentSelectedIndex < 0)
            currentSelectedIndex = menuButtons.Count - 1;
            
        UpdateSelection();
        
        navigationResetCoroutine = StartCoroutine(ResetNavigationFlag());
    }
    
    public void NavigateDown()
    {
        if (navigationResetCoroutine != null)
        {
            StopCoroutine(navigationResetCoroutine);
        }

        if (isNavigating)
        {
            if (enableLogging)
                Debug.Log("NavigateDown blocked - already navigating");
            return;
        }
            
        isNavigating = true;
        
        if (enableLogging)
            Debug.Log("NavigateDown called, current index: " + currentSelectedIndex);
        
        ResetButtonState(menuButtons[currentSelectedIndex]);
        
        currentSelectedIndex++;
        if (currentSelectedIndex >= menuButtons.Count)
            currentSelectedIndex = 0;
            
        UpdateSelection();
        
        navigationResetCoroutine = StartCoroutine(ResetNavigationFlag());
    }
    
    public void SelectCurrentItem()
    {
        if (enableLogging)
            Debug.Log("SelectCurrentItem called, current index: " + currentSelectedIndex);
        
        if (confirmSound != null)
            confirmSound.Play();
            
        string selectedItemName = menuButtons[currentSelectedIndex].menuItem.name;
        Debug.Log("Selected: " + selectedItemName);
        
        switch (selectedItemName)
        {
            case "StartGame":
                Debug.Log("Starting the game...");
                break;
            case "Settings":
                Debug.Log("Opening settings...");
                break;
            case "Credits":
                Debug.Log("Showing credits...");
                break;
            // Add more cases as needed
            default:
                Debug.Log("No action defined for menu item: " + selectedItemName);
                break;
        }
    }
    
    void UpdateSelection()
    {
        if (currentSelectedIndex < 0 || currentSelectedIndex >= menuButtons.Count)
        {
            Debug.LogError("UpdateSelection: Index out of range: " + currentSelectedIndex);
            return;
        }
    
        if (selectionSound != null)
            selectionSound.Play();
            
        MenuButton selectedButton = menuButtons[currentSelectedIndex];
        
        if (selectedButton.leftArrow != null)
            selectedButton.leftArrow.SetActive(true);
            
        if (selectedButton.rightArrow != null)
            selectedButton.rightArrow.SetActive(true);
            
        if (selectedButton.menuText != null)
        {
            Color textColor = selectedButton.highlightedColor;
            textColor.a = selectedButton.menuText.color.a;
            selectedButton.menuText.color = textColor;
            
            if (enableLogging)
                Debug.Log($"Updated text color for {selectedButton.menuItem.name}, preserved alpha: {textColor.a}");
        }
            
        if (selectedButton.menuText != null)
        {
            selectedButton.menuText.transform.localScale = new Vector3(0.21f, 0.21f, 0.21f);
            
            if (enableLogging)
                Debug.Log($"Set text scale to (0.21, 0.21, 0.21) for {selectedButton.menuItem.name}");
        }
        
        Debug.Log("Updated selection to index: " + currentSelectedIndex + ", item: " + selectedButton.menuItem.name);
    }
    
    void ResetButtonState(MenuButton button)
    {
        if (button.leftArrow != null)
            button.leftArrow.SetActive(false);
            
        if (button.rightArrow != null)
            button.rightArrow.SetActive(false);
            
        if (button.menuText != null)
        {
            Color textColor = button.normalColor;
            textColor.a = button.menuText.color.a;
            button.menuText.color = textColor;
        }
            
        button.menuItem.transform.localScale = button.originalScale;
    }
    
    IEnumerator ResetNavigationFlag()
    {
        yield return new WaitForSeconds(0.15f);
        isNavigating = false;
        navigationResetCoroutine = null;
        
        if (enableLogging)
            Debug.Log("Navigation flag reset, now allowing navigation again");
    }
    
    public void ValidateMenuSetup()
    {
        Debug.Log("Validating menu setup...");
        
        if (menuButtons.Count == 0)
        {
            Debug.LogError("No menu buttons configured!");
            return;
        }
        
        for (int i = 0; i < menuButtons.Count; i++)
        {
            MenuButton button = menuButtons[i];
            Debug.Log("Menu item " + i + ": " + (button.menuItem != null ? button.menuItem.name : "NULL"));
            
            if (button.menuItem == null)
                Debug.LogError("Menu item " + i + " has no GameObject assigned!");
                
            if (button.menuText == null)
                Debug.LogError("Menu item " + i + " has no Text component assigned!");
            else
                Debug.Log("Menu item " + i + " text color: " + button.menuText.color + " (alpha: " + button.menuText.color.a + ")");
                
            if (button.leftArrow == null || button.rightArrow == null)
                Debug.LogWarning("Menu item " + i + " is missing arrow indicators!");
        }
    }
    
    public void ForceResetNavigation()
    {
        isNavigating = false;
        if (navigationResetCoroutine != null)
        {
            StopCoroutine(navigationResetCoroutine);
            navigationResetCoroutine = null;
        }
        Debug.Log("Navigation forcibly reset");
    }
}
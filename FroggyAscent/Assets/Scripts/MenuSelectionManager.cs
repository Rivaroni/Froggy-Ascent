using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;
using UnityEngine.SceneManagement;

public class MenuSelectionManager : MonoBehaviour
{
    [System.Serializable]
    public class MenuButton
    {
        public GameObject menuItem;
        public GameObject textItem;
        public TMP_Text menuText;
        public GameObject leftArrow;
        public GameObject rightArrow;
        public Color normalColor = Color.white;
        public Color highlightedColor = Color.yellow;
        
        [HideInInspector] public Vector3 originalScale;
        [HideInInspector] public Vector3 originalPosition;
        [HideInInspector] public Vector3 originalLeftArrowPos;
        [HideInInspector] public Vector3 originalRightArrowPos;
        [HideInInspector] public Vector3 originalLeftArrowScale;
        [HideInInspector] public Vector3 originalRightArrowScale;
        [HideInInspector] public Vector3 originalTextScale;
        [HideInInspector] public Vector3 originalTextItemScale;
    }

    [Header("Menu Settings")]
    public List<MenuButton> menuButtons = new List<MenuButton>();
    
    [Header("Audio Settings")]
    public AudioSource selectionSound;
    public AudioSource confirmSound;
    
    [Header("Animation Settings")]
    public float scaleDuration = 0.3f;
    public float colorChangeDuration = 0.2f;
    public float selectedScale = 1.15f;
    public float textShakeStrength = 0.03f;
    public int textShakeVibrato = 10;
    public float textShakeRandomness = 70f;
    public float textShakeDuration = 0.5f;
    public float continuousShakeStrength = 0.01f;
    public float arrowShakeStrength = 0.06f;
    public int arrowShakeVibrato = 3;
    public float arrowShakeRandomness = 40f;
    public float arrowShakeDuration = 0.8f;
    public float arrowPulseDuration = 0.95f;
    public float arrowPulseScale = 1.08f;
    public float arrowMoveDistance = .1f;       
    public float arrowMoveDuration = 0.90f;      
    public float textPulseDuration = 0.65f;     
    public float textPulseScale = 1.03f;         
    public float textSelectionScale = 1.08f;    
    public float textSelectionDuration = 0.25f;  
    public float textAnimationOffset = 0.35f;   
    
    [Header("Debug")]
    public bool enableLogging = true;

    private int currentSelectedIndex = 0;
    private bool isNavigating = false;
    private Coroutine navigationResetCoroutine;
    private Dictionary<string, Tween> activeTweens = new Dictionary<string, Tween>();
    private bool isInitialized = false;

    void Awake()
    {
        StoreOriginalTransforms();
    }

    void Start()
    {
        StoreOriginalTransforms();
        SetInitialButtonStates();
        
//        Debug.Log("Menu has " + menuButtons.Count + " items configured.");
        
        isInitialized = true;
        UpdateSelection(false);
    }
    
    void OnDisable()
    {
        KillAllTweens();
    }

    private void StoreOriginalTransforms()
    {
        foreach (MenuButton button in menuButtons)
        {
            if (button.menuItem != null)
            {
                button.originalScale = button.menuItem.transform.localScale;
                button.originalPosition = button.menuItem.transform.localPosition;
                
                if (button.leftArrow != null)
                {
                    button.originalLeftArrowPos = button.leftArrow.transform.localPosition;
                    button.originalLeftArrowScale = button.leftArrow.transform.localScale;
                }
                    
                if (button.rightArrow != null)
                {
                    button.originalRightArrowPos = button.rightArrow.transform.localPosition;
                    button.originalRightArrowScale = button.rightArrow.transform.localScale;
                }
                
                if (button.menuText != null)
                {
                    button.originalTextScale = button.menuText.transform.localScale;
                }

                if (button.textItem != null)
                {
                    button.originalTextItemScale = button.textItem.transform.localScale;
                }
            }
        }
    }

    private void SetInitialButtonStates()
    {
        foreach (MenuButton button in menuButtons)
        {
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

    PauseManager pauseManager = FindObjectOfType<PauseManager>();
    
    switch (selectedItemName)
    {
        case "StartGame":
        if (PixelTransition.Instance != null)
        {
            PixelTransition.Instance.TransitionToScene("Main");
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        }
            break;
        case "ResumeGame":
            if(pauseManager != null)
                pauseManager.Resume();
            break;
        case "Settings":
            Debug.Log("Opening settings...");
            break;
        case "Credits":
            Debug.Log("Showing credits...");
            break;
        case "Exit":
        PlayerSaveSystem playerSaveSystem = FindObjectOfType<PlayerSaveSystem>();
        PlayerCollisionController collisionController = FindObjectOfType<PlayerCollisionController>();

        if(collisionController != null)
        {
            collisionController.isExiting = true;
        }
        
        if (playerSaveSystem != null && collisionController != null && collisionController.IsGrounded())
        {
            playerSaveSystem.ManualSavePosition();
            Debug.Log("Player position saved before exiting to menu");
        }
        else if (playerSaveSystem != null)
        {
            playerSaveSystem.SaveToNearestCheckpoint();
            Debug.Log("Player not grounded - saving to nearest checkpoint before exiting");
        }
        
        if (pauseManager != null && pauseManager.IsPaused())
        {
            Time.timeScale = 1f;
            
            if (pauseManager.pauseMenu != null)
                pauseManager.pauseMenu.SetActive(false);
        }
        
        if (PixelTransition.Instance != null)
        {
            PixelTransition.Instance.TransitionToScene("Menu");
        }
        else
        {
            SceneManager.LoadScene("Menu");
        }
        break;
        default:
            Debug.Log("No action defined for menu item: " + selectedItemName);
            break;
    }
}
    
    void UpdateSelection(bool instant = false)
    {
        if (currentSelectedIndex < 0 || currentSelectedIndex >= menuButtons.Count)
        {
            Debug.LogError("UpdateSelection: Index out of range: " + currentSelectedIndex);
            return;
        }
    
        if (selectionSound != null && !instant && isInitialized)
            selectionSound.Play();
            
        MenuButton selectedButton = menuButtons[currentSelectedIndex];
        
        if (selectedButton.leftArrow != null)
        {
            selectedButton.leftArrow.SetActive(true);
            Vector3 squashedScale = selectedButton.originalLeftArrowScale;
            squashedScale.y = 0f;
            selectedButton.leftArrow.transform.localScale = squashedScale;
            selectedButton.leftArrow.transform.DOScale(selectedButton.originalLeftArrowScale, 0.15f)
                .SetEase(Ease.OutElastic, 0.3f, 0.7f)
                .SetUpdate(true);
        }
            
        if (selectedButton.rightArrow != null)
        {
            selectedButton.rightArrow.SetActive(true);
            Vector3 squashedScale = selectedButton.originalRightArrowScale;
            squashedScale.y = 0f;
            selectedButton.rightArrow.transform.localScale = squashedScale;
            selectedButton.rightArrow.transform.DOScale(selectedButton.originalRightArrowScale, 0.15f)
                .SetEase(Ease.OutElastic, 0.3f, 0.7f)
                .SetUpdate(true);
        }
        
        if (!instant && selectedButton.leftArrow != null && selectedButton.rightArrow != null)
        {
            AnimateArrows(selectedButton);
        }
            
        if (selectedButton.menuText != null)
        {
            Color targetColor = selectedButton.highlightedColor;
            targetColor.a = selectedButton.menuText.color.a;
            selectedButton.menuText.color = targetColor;
            
            if (!instant && isInitialized)
            {
                AnimateTextChoppy(selectedButton);
            }
            
            if (enableLogging)
                Debug.Log($"Updated text for {selectedButton.menuItem.name}");
        }
        
       // Debug.Log("Updated selection to index: " + currentSelectedIndex + ", item: " + selectedButton.menuItem.name);
    }
    
    void ResetButtonState(MenuButton button)
    {
        KillTweensForButton(button);
        
        if (button.leftArrow != null)
        {
            Vector3 squashedScale = button.originalLeftArrowScale;
            squashedScale.y = 0f;
            button.leftArrow.transform.DOScale(squashedScale, 0.1f)
                .SetEase(Ease.InQuad)
                .SetUpdate(true)
                .OnComplete(() => button.leftArrow.SetActive(false));
        }
            
        if (button.rightArrow != null)
        {
            Vector3 squashedScale = button.originalRightArrowScale;
            squashedScale.y = 0f;
            button.rightArrow.transform.DOScale(squashedScale, 0.1f)
                .SetEase(Ease.InQuad)
                .SetUpdate(true)
                .OnComplete(() => button.rightArrow.SetActive(false));
        }
        
        if (button.menuText != null)
        {
            Color targetColor = button.normalColor;
            targetColor.a = button.menuText.color.a;
            button.menuText.color = targetColor;
        }

        if (button.textItem != null)
        {
            button.textItem.transform.localScale = button.originalTextItemScale;
        }
    }
    
    void AnimateArrows(MenuButton button)
    {
        if (button.leftArrow != null)
            KillTweenForObject(button.leftArrow);
            
        if (button.rightArrow != null)
            KillTweenForObject(button.rightArrow);
            
        Sequence pulseSequence = DOTween.Sequence();
        pulseSequence.SetUpdate(true);
        
        pulseSequence.AppendInterval(0.15f);
        
        // Initial appear animation - squash from flat to normal
        if (button.leftArrow != null)
        {
            button.leftArrow.SetActive(true);
            Vector3 squashedScale = button.originalLeftArrowScale;
            squashedScale.y = 0f;
            button.leftArrow.transform.localScale = squashedScale;
            button.leftArrow.transform.DOScale(button.originalLeftArrowScale, 0.15f)
                .SetEase(Ease.OutElastic, 0.3f, 0.7f)
                .SetUpdate(true);
        }
        
        if (button.rightArrow != null)
        {
            button.rightArrow.SetActive(true);
            Vector3 squashedScale = button.originalRightArrowScale;
            squashedScale.y = 0f;
            button.rightArrow.transform.localScale = squashedScale;
            button.rightArrow.transform.DOScale(button.originalRightArrowScale, 0.15f)
                .SetEase(Ease.OutElastic, 0.3f, 0.7f)
                .SetUpdate(true);
        }
        
        pulseSequence.Append(DOTween.To(() => 0f, x => {
            if (button.leftArrow != null)
                button.leftArrow.transform.localScale = button.originalLeftArrowScale * (1f + (arrowPulseScale - 1f) * x);
                
            if (button.rightArrow != null)
                button.rightArrow.transform.localScale = button.originalRightArrowScale * (1f + (arrowPulseScale - 1f) * x);
        }, 1f, arrowPulseDuration / 2).SetEase(Ease.InOutSine).SetUpdate(true));
        
        pulseSequence.Append(DOTween.To(() => 1f, x => {
            if (button.leftArrow != null)
                button.leftArrow.transform.localScale = button.originalLeftArrowScale * (1f + (arrowPulseScale - 1f) * (1f - x));
                
            if (button.rightArrow != null)
                button.rightArrow.transform.localScale = button.originalRightArrowScale * (1f + (arrowPulseScale - 1f) * (1f - x));
        }, 0f, arrowPulseDuration / 2).SetEase(Ease.InOutSine).SetUpdate(true));
        
        pulseSequence.SetLoops(-1, LoopType.Restart);
        
        if (button.leftArrow != null)
            StoreTween(button.leftArrow, pulseSequence, "pulse");
            
        if (button.leftArrow != null)
        {
            Sequence leftMoveSequence = DOTween.Sequence();
            leftMoveSequence.SetUpdate(true);
            
            leftMoveSequence.AppendInterval(0.2f);
            
            leftMoveSequence.AppendCallback(() => {
                button.leftArrow.transform.localPosition = button.originalLeftArrowPos;
            });
            leftMoveSequence.AppendInterval(arrowMoveDuration);
            
            leftMoveSequence.AppendCallback(() => {
                Vector3 newPos = button.originalLeftArrowPos;
                newPos.x += arrowMoveDistance;
                button.leftArrow.transform.localPosition = newPos;
            });
            leftMoveSequence.AppendInterval(arrowMoveDuration);
            
            leftMoveSequence.AppendCallback(() => {
                button.leftArrow.transform.localPosition = button.originalLeftArrowPos;
            });
            leftMoveSequence.AppendInterval(arrowMoveDuration * 1.2f);
            
            leftMoveSequence.SetLoops(-1, LoopType.Restart);
            
            StoreTween(button.leftArrow, leftMoveSequence, "move");
        }
        
        if (button.rightArrow != null)
        {
            Sequence rightMoveSequence = DOTween.Sequence();
            rightMoveSequence.SetUpdate(true);
            
            rightMoveSequence.AppendInterval(0.2f);
            
            rightMoveSequence.AppendCallback(() => {
                button.rightArrow.transform.localPosition = button.originalRightArrowPos;
            });
            rightMoveSequence.AppendInterval(arrowMoveDuration);
            
            rightMoveSequence.AppendCallback(() => {
                Vector3 newPos = button.originalRightArrowPos;
                newPos.x -= arrowMoveDistance;
                button.rightArrow.transform.localPosition = newPos;
            });
            rightMoveSequence.AppendInterval(arrowMoveDuration);
            
            rightMoveSequence.AppendCallback(() => {
                button.rightArrow.transform.localPosition = button.originalRightArrowPos;
            });
            rightMoveSequence.AppendInterval(arrowMoveDuration * 1.2f);
            
            rightMoveSequence.SetLoops(-1, LoopType.Restart);
            
            StoreTween(button.rightArrow, rightMoveSequence, "move");
        }
        
        if (button.leftArrow != null)
        {
            Tween leftShakeTween = button.leftArrow.transform
                .DOShakeRotation(arrowShakeDuration, arrowShakeStrength, arrowShakeVibrato, arrowShakeRandomness, false)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true);
            StoreTween(button.leftArrow, leftShakeTween, "shake");
        }
        
        if (button.rightArrow != null)
        {
            Tween rightShakeTween = button.rightArrow.transform
                .DOShakeRotation(arrowShakeDuration, arrowShakeStrength, arrowShakeVibrato, arrowShakeRandomness, false)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true);
            StoreTween(button.rightArrow, rightShakeTween, "shake");
        }
    }
    
    void AnimateTextChoppy(MenuButton button)
    {
        if (button.menuText == null || button.textItem == null) return;
        
        KillTweenForObject(button.textItem);
        
        Sequence textSequence = DOTween.Sequence();
        textSequence.SetUpdate(true);
        
        textSequence.AppendInterval(textAnimationOffset);
        
        float[] scaleSteps = new float[] {
            1.0f,           
            1.01f,          
            1.02f,          
            1.03f,          
            1.02f,          
            1.01f,         
            1.0f           
        };
        
        float stepDuration = textPulseDuration / (scaleSteps.Length - 1);
        
        for (int i = 0; i < scaleSteps.Length; i++)
        {
            float scaleValue = scaleSteps[i];
            
            textSequence.AppendCallback(() => {
                Vector3 newScale = new Vector3(
                    button.originalTextItemScale.x * scaleValue,
                    button.originalTextItemScale.y * scaleValue,
                    button.originalTextItemScale.z
                );
                button.textItem.transform.localScale = newScale;
            });
            
            if (i < scaleSteps.Length - 1)
            {
                textSequence.AppendInterval(stepDuration);
            }
        }
        
        textSequence.SetLoops(-1, LoopType.Restart);
        
        StoreTween(button.textItem, textSequence, "pulse");
    }
    
    IEnumerator ResetNavigationFlag()
    {
        float waitDuration = 0.15f;
        float startTime = Time.unscaledTime;
        
        while (Time.unscaledTime < startTime + waitDuration)
        {
            yield return null;
        }
        
        isNavigating = false;
        navigationResetCoroutine = null;
        
        if (enableLogging)
            Debug.Log("Navigation flag reset, now allowing navigation again");
    }
    
    void StoreTween(GameObject obj, Tween tween, string tag = "")
    {
        string key = obj.GetInstanceID() + "_" + tag;
        
        if (activeTweens.ContainsKey(key))
        {
            activeTweens[key].Kill();
        }
        
        activeTweens[key] = tween;
    }
    
    void KillTweenForObject(GameObject obj, string tag = "")
    {
        if (obj == null) return;
        
        string key = obj.GetInstanceID() + "_" + tag;
        
        if (!string.IsNullOrEmpty(tag))
        {
            if (activeTweens.ContainsKey(key))
            {
                activeTweens[key].Kill();
                activeTweens.Remove(key);
            }
        }
        else
        {
            List<string> keysToRemove = new List<string>();
            
            foreach (var kvp in activeTweens)
            {
                if (kvp.Key.StartsWith(obj.GetInstanceID().ToString()))
                {
                    kvp.Value.Kill();
                    keysToRemove.Add(kvp.Key);
                }
            }
            
            foreach (string keyToRemove in keysToRemove)
            {
                activeTweens.Remove(keyToRemove);
            }
        }
    }
    
    void KillTweensForButton(MenuButton button)
    {
        if (button.menuItem != null)
            KillTweenForObject(button.menuItem);
            
        if (button.menuText != null)
            KillTweenForObject(button.menuText.gameObject);
            
        if (button.leftArrow != null)
            KillTweenForObject(button.leftArrow);
            
        if (button.rightArrow != null)
            KillTweenForObject(button.rightArrow);

        if (button.textItem != null)
            KillTweenForObject(button.textItem);
    }
    
    void KillAllTweens()
    {
        foreach (var tween in activeTweens.Values)
        {
            tween.Kill();
        }
        
        activeTweens.Clear();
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
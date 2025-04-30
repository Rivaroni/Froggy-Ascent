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

    [System.Serializable]
    public class MenuUIGroup
    {
        public string groupName;
        public GameObject uiContainer;
        public List<MenuButton> menuButtons = new List<MenuButton>();
        public int defaultSelectedIndex = 0;
        [HideInInspector] public int currentSelectedIndex = 0;
    }

    [Header("Menu UI Groups")]
    public List<MenuUIGroup> menuGroups = new List<MenuUIGroup>();

    [Header("Audio Settings")]
    public AudioSource selectionSound;
    public AudioSource confirmSound;

    public GameObject leftMoveButton;
    public GameObject rightMoveButton;
    public GameObject modeButton;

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

    private string currentGroupName = "";
    private bool isNavigating = false;
    private Coroutine navigationResetCoroutine;
    private Dictionary<string, Tween> activeTweens = new Dictionary<string, Tween>();
    private bool isInitialized = false;

    private float scrollVolume = 0.4f;
    private float confirmVolume = 0.6f;

    void Awake()
    {
        StoreOriginalTransforms();
    }

    void Start()
    {
        StoreOriginalTransforms();
        SetInitialButtonStates();

        // Start with the first group active if available
        if (menuGroups.Count > 0)
        {
            SetActiveGroup(menuGroups[0].groupName);
        }

        isInitialized = true;
    }

    void OnDisable()
    {
        KillAllTweens();
    }

    public void HideAllMenus()
{
    // Kill all active animations
    KillAllTweens();
    
    // Reset all button states
    foreach (var group in menuGroups)
    {
        // Reset the selection index to default
        group.currentSelectedIndex = group.defaultSelectedIndex;
        
        // Reset all buttons in the group
        foreach (MenuButton button in group.menuButtons)
        {
            ResetButtonState(button);
        }
        
        // Hide the UI container
        if (group.uiContainer != null)
        {
            group.uiContainer.SetActive(false);
        }
    }
    
    // Clear current group name
    currentGroupName = "";
    
    // Reset navigation flag
    isNavigating = false;
    
    if (navigationResetCoroutine != null)
    {
        StopCoroutine(navigationResetCoroutine);
        navigationResetCoroutine = null;
    }
}

    private void StoreOriginalTransforms()
    {
        foreach (var group in menuGroups)
        {
            foreach (MenuButton button in group.menuButtons)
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
    }

    private void SetInitialButtonStates()
    {
        foreach (var group in menuGroups)
        {
            foreach (MenuButton button in group.menuButtons)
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

            // Set initial selected index
            group.currentSelectedIndex = group.defaultSelectedIndex;
        }
    }

    public void SetActiveGroup(string groupName)
    {
        if (string.IsNullOrEmpty(groupName))
            return;

        if (!string.IsNullOrEmpty(currentGroupName))
        {
            MenuUIGroup previousGroup = GetMenuGroup(currentGroupName);
            if (previousGroup != null && previousGroup.currentSelectedIndex < previousGroup.menuButtons.Count)
            {
                ResetButtonState(previousGroup.menuButtons[previousGroup.currentSelectedIndex]);
            }
        }

        MenuUIGroup targetGroup = GetMenuGroup(groupName);
        if (targetGroup == null)
        {
            Debug.LogError($"Menu group '{groupName}' not found!");
            return;
        }

        foreach (var group in menuGroups)
        {
            if (group.uiContainer != null)
            {
                bool shouldBeActive = (group.groupName == groupName);
                group.uiContainer.SetActive(shouldBeActive);
            }
        }

        currentGroupName = groupName;

        if (targetGroup.menuButtons.Count > 0)
        {
            if (targetGroup.currentSelectedIndex >= targetGroup.menuButtons.Count)
                targetGroup.currentSelectedIndex = 0;

            UpdateSelection(true);

            StartCoroutine(StartMenuAnimationsDelayed(targetGroup));
        }

        if (enableLogging)
            Debug.Log($"Activated menu group: {groupName}");
    }

    private IEnumerator StartMenuAnimationsDelayed(MenuUIGroup group)
    {
        yield return new WaitForSecondsRealtime(0.1f);

        if (group.menuButtons.Count > 0 && group.currentSelectedIndex < group.menuButtons.Count)
        {
            MenuButton selectedButton = group.menuButtons[group.currentSelectedIndex];

            if (selectedButton.leftArrow != null && selectedButton.rightArrow != null)
            {
                AnimateArrows(selectedButton);
            }

            if (selectedButton.menuText != null && selectedButton.textItem != null)
            {
                AnimateTextChoppy(selectedButton);
            }

            if (enableLogging)
                Debug.Log($"Started delayed animations for {selectedButton.menuItem.name}");
        }
    }

    public void NavigateUp()
    {
        MenuUIGroup currentGroup = GetMenuGroup(currentGroupName);
        if (currentGroup == null || currentGroup.menuButtons.Count <= 1)
            return;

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
            Debug.Log("NavigateUp called, current index: " + currentGroup.currentSelectedIndex);

        ResetButtonState(currentGroup.menuButtons[currentGroup.currentSelectedIndex]);

        currentGroup.currentSelectedIndex--;
        if (currentGroup.currentSelectedIndex < 0)
            currentGroup.currentSelectedIndex = currentGroup.menuButtons.Count - 1;

        UpdateSelection();

        AudioManager.Instance.PlaySFXPitch("scroll", scrollVolume, 0.9f,1.1f);


        navigationResetCoroutine = StartCoroutine(ResetNavigationFlag());
    }

    public void NavigateDown()
    {
        MenuUIGroup currentGroup = GetMenuGroup(currentGroupName);
        if (currentGroup == null || currentGroup.menuButtons.Count <= 1)
            return;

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
            Debug.Log("NavigateDown called, current index: " + currentGroup.currentSelectedIndex);

        ResetButtonState(currentGroup.menuButtons[currentGroup.currentSelectedIndex]);

        currentGroup.currentSelectedIndex++;
        if (currentGroup.currentSelectedIndex >= currentGroup.menuButtons.Count)
            currentGroup.currentSelectedIndex = 0;

        UpdateSelection();

        AudioManager.Instance.PlaySFXPitch("scroll", scrollVolume, 0.9f,1.1f);

        navigationResetCoroutine = StartCoroutine(ResetNavigationFlag());
    }

    public void SelectCurrentItem()
    {
        MenuUIGroup currentGroup = GetMenuGroup(currentGroupName);
        if (currentGroup == null || currentGroup.menuButtons.Count == 0 ||
            currentGroup.currentSelectedIndex >= currentGroup.menuButtons.Count)
            return;

        if (enableLogging)
            Debug.Log("SelectCurrentItem called, current index: " + currentGroup.currentSelectedIndex);

        AudioManager.Instance.PlaySFXPitch("selected",confirmVolume, 0.9f,1.1f);

        string selectedItemName = currentGroup.menuButtons[currentGroup.currentSelectedIndex].menuItem.name;
        Debug.Log("Selected: " + selectedItemName);

        AudioManager.Instance.StopMusic();

        PauseManager pauseManager = FindObjectOfType<PauseManager>();

        // Process the menu item action based on its name and current context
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
                if (pauseManager != null)
                    pauseManager.Resume();
                break;
            case "Settings":
                Debug.Log("Opening settings...");
                SetActiveGroup("Settings");
                break;
            case "SettingsGame":
                SetActiveGroup("Settings");
                break;
            case "BackToMenu":
                SetActiveGroup("MainMenu");
                break;
            case "BackToPause":
                SetActiveGroup("PauseMenu");
                break;
            case "BackToSettings":
                if(leftMoveButton != null && rightMoveButton != null)
                    leftMoveButton.SetActive(true);
                    rightMoveButton.SetActive(true);
                SetActiveGroup("Settings");
                break;
            case "Audio":
                if(leftMoveButton != null && rightMoveButton != null)
                    leftMoveButton.SetActive(false);
                    rightMoveButton.SetActive(false);
                SetActiveGroup("AudioMenu");
                break;
            case "Credits":
                Debug.Log("Showing credits...");
                break;
            case "Exit":
                PlayerSaveSystem playerSaveSystem = FindObjectOfType<PlayerSaveSystem>();
                PlayerCollisionController collisionController = FindObjectOfType<PlayerCollisionController>();

                if (collisionController != null)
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
                // For any custom actions not defined here, we'll use a simple event system
                SendMenuItemEvent(selectedItemName);
                break;
        }
    }

    // For custom menu actions
    private void SendMenuItemEvent(string itemName)
    {
        // This could be expanded with a more comprehensive event system if needed
        switch (itemName)
        {
            // Add any custom menu actions here
            default:
                Debug.Log($"No action defined for menu item: {itemName}");
                break;
        }
    }

   void UpdateSelection(bool instant = false)
{
    MenuUIGroup currentGroup = GetMenuGroup(currentGroupName);
    if (currentGroup == null || currentGroup.menuButtons.Count == 0)
        return;

    int selectionIndex = currentGroup.currentSelectedIndex;
    if (selectionIndex < 0 || selectionIndex >= currentGroup.menuButtons.Count)
    {
        Debug.LogError("UpdateSelection: Index out of range: " + selectionIndex);
        return;
    }

    if (selectionSound != null && !instant && isInitialized)
        selectionSound.Play();

    MenuButton selectedButton = currentGroup.menuButtons[selectionIndex];

    if (selectedButton.leftArrow != null)
    {
        selectedButton.leftArrow.SetActive(true);
        selectedButton.leftArrow.transform.localScale = selectedButton.originalLeftArrowScale;
    }

    if (selectedButton.rightArrow != null)
    {
        selectedButton.rightArrow.SetActive(true);
        selectedButton.rightArrow.transform.localScale = selectedButton.originalRightArrowScale;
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
}

    private MenuUIGroup GetMenuGroup(string groupName)
    {
        return menuGroups.Find(g => g.groupName == groupName);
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

        pulseSequence.Append(DOTween.To(() => 0f, x =>
        {
            if (button.leftArrow != null)
                button.leftArrow.transform.localScale = button.originalLeftArrowScale * (1f + (arrowPulseScale - 1f) * x);

            if (button.rightArrow != null)
                button.rightArrow.transform.localScale = button.originalRightArrowScale * (1f + (arrowPulseScale - 1f) * x);
        }, 1f, arrowPulseDuration / 2).SetEase(Ease.InOutSine).SetUpdate(true));

        pulseSequence.Append(DOTween.To(() => 1f, x =>
        {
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

            leftMoveSequence.AppendCallback(() =>
            {
                button.leftArrow.transform.localPosition = button.originalLeftArrowPos;
            });
            leftMoveSequence.AppendInterval(arrowMoveDuration);

            leftMoveSequence.AppendCallback(() =>
            {
                Vector3 newPos = button.originalLeftArrowPos;
                newPos.x += arrowMoveDistance;
                button.leftArrow.transform.localPosition = newPos;
            });
            leftMoveSequence.AppendInterval(arrowMoveDuration);

            leftMoveSequence.AppendCallback(() =>
            {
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

            rightMoveSequence.AppendCallback(() =>
            {
                button.rightArrow.transform.localPosition = button.originalRightArrowPos;
            });
            rightMoveSequence.AppendInterval(arrowMoveDuration);

            rightMoveSequence.AppendCallback(() =>
            {
                Vector3 newPos = button.originalRightArrowPos;
                newPos.x -= arrowMoveDistance;
                button.rightArrow.transform.localPosition = newPos;
            });
            rightMoveSequence.AppendInterval(arrowMoveDuration);

            rightMoveSequence.AppendCallback(() =>
            {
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

            textSequence.AppendCallback(() =>
            {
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

        if (menuGroups.Count == 0)
        {
            Debug.LogError("No menu groups configured!");
            return;
        }

        foreach (var group in menuGroups)
        {
            Debug.Log($"Group: {group.groupName}, Container: {(group.uiContainer != null ? group.uiContainer.name : "NULL")}, Buttons: {group.menuButtons.Count}");

            if (group.uiContainer == null)
                Debug.LogError($"Group '{group.groupName}' has no UI container assigned!");

            if (group.menuButtons.Count == 0)
                Debug.LogError($"Group '{group.groupName}' has no menu buttons!");

            for (int i = 0; i < group.menuButtons.Count; i++)
            {
                MenuButton button = group.menuButtons[i];
                Debug.Log($"  Button {i}: {(button.menuItem != null ? button.menuItem.name : "NULL")}");

                if (button.menuItem == null)
                    Debug.LogError($"Group '{group.groupName}', button {i} has no GameObject assigned!");

                if (button.menuText == null)
                    Debug.LogError($"Group '{group.groupName}', button {i} has no Text component assigned!");

                if (button.leftArrow == null || button.rightArrow == null)
                    Debug.LogWarning($"Group '{group.groupName}', button {i} is missing arrow indicators!");
            }
        }
    }
}


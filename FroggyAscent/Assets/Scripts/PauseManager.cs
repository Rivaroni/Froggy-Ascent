using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PauseManager : MonoBehaviour
{
    [Header("Pause Settings")]
    [SerializeField] private bool isPaused = false;
    
    public UnityEvent onGamePaused;
    public UnityEvent onGameResumed;
    
    [SerializeField] public GameObject pauseMenu;
    [SerializeField] private MenuSelectionManager menuManager;
    [SerializeField] private PlayerInputController playerInputController;
    
    private bool modeButtonWasActive = false;
    private float pauseVolume = 0.5f;

    void Start()
    {
        //Resume();
        
        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if(playerInputController != null)
            playerInputController.enabled = true;
    }

    public void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;
        
        if (pauseMenu != null)
            pauseMenu.SetActive(true);

        AudioManager.Instance.PlaySFXPitch("pause",pauseVolume,1.2f,1.3f);
        AudioManager.Instance.StopMusic();

        if (menuManager != null)
        {
            if (menuManager.modeButton != null)
            {
                modeButtonWasActive = menuManager.modeButton.activeSelf;
                menuManager.modeButton.SetActive(false);
            }
            
            menuManager.gameObject.SetActive(true);
            menuManager.SetActiveGroup("PauseMenu");
        }

        if(playerInputController != null)
            playerInputController.enabled = false;
        
        onGamePaused?.Invoke();
    }

    public void Resume()
    {
        isPaused = false;
        Time.timeScale = 1f;
        
        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        AudioManager.Instance.PlaySFXPitch("pause",pauseVolume,0.7f,0.8f);
        AudioManager.Instance.PlayMusic("stage1",0.1f);

        if (menuManager != null)
        {
            if (menuManager.modeButton != null)
            {
                menuManager.modeButton.SetActive(modeButtonWasActive);
            }
            
            if (menuManager.leftMoveButton != null)
                menuManager.leftMoveButton.SetActive(true);
                
            if (menuManager.rightMoveButton != null)
                menuManager.rightMoveButton.SetActive(true);
                
            
            menuManager.HideAllMenus();
            
            menuManager.gameObject.SetActive(false);
        }

        if(playerInputController != null)
            playerInputController.enabled = true;
        
        onGameResumed?.Invoke();
    }

    public void TogglePause()
    {
        if (isPaused)
            Resume();
        else
            Pause();
    }

    public bool IsPaused()
    {
        return isPaused;
    }
}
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
    [SerializeField] private GameObject menuManager;
    [SerializeField] private PlayerInputController playerInputController;

    void Start()
    {
        Resume();
        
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

        if (menuManager != null)
            menuManager.SetActive(true);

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

        if (menuManager != null)
            menuManager.SetActive(false);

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
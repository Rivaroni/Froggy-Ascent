using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PauseManager : MonoBehaviour
{
    public GameObject modeButton;

    void Start()
    {
        modeButton.SetActive(false);
    }

    public void ToggleModeButton()
    {
        modeButton.SetActive(!modeButton.activeSelf);
    }
}

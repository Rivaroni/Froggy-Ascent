using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LogoManager : MonoBehaviour
{
    public void LoadNextScene()
    {
            if (PixelTransition.Instance != null)
            {
                PixelTransition.Instance.TransitionToScene("Menu");
            }
    }
}

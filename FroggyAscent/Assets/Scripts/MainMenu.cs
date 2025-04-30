using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MainMenu : MonoBehaviour
{
    void Start()
    {
        StartCoroutine(StartMenuMusic());
    }

    IEnumerator StartMenuMusic()
    {
        yield return new WaitForSeconds(0.5f);

        AudioManager.Instance.PlayMusic("menu",0.1f);
    }
}

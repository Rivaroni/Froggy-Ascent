using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrappleFly : MonoBehaviour
{
    public GameObject grappleModeButton;
    public string playerPrefKey = "GrappleFlyCollected";

    private void Start()
    {
        if (PlayerPrefs.GetInt(playerPrefKey, 0) == 1)
        {
            grappleModeButton.SetActive(true);
            gameObject.SetActive(false);
        }
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.gameObject.tag == "Player")
        {
            grappleModeButton.SetActive(true);
            
            PlayerPrefs.SetInt(playerPrefKey, 1);
            PlayerPrefs.Save();
            
            gameObject.SetActive(false);
        }    
    }
}
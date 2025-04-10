using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrappleFly : MonoBehaviour
{
    public GameObject grappleModeButton;

    void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.gameObject.tag == "Player")
        {
            grappleModeButton.SetActive(true);
            gameObject.SetActive(false);
        }    
    }

}

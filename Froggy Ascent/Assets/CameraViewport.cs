using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraViewport : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log(Camera.main.pixelRect = new Rect(0, 0, Screen.width, Screen.height));
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

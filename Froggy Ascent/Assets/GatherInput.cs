using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GatherInput : MonoBehaviour
{
    public float valueX;
    public bool jumpInput;

    private void Update()
    {
        // Get horizontal input
        valueX = Input.GetAxis("Horizontal");

        // Detect jump input
        jumpInput = Input.GetButton("Jump");

        // Detect escape key to quit
        if (Input.GetKey(KeyCode.Escape))
        {
            Application.Quit();
        }
    }
}
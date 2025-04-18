using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerDebug : MonoBehaviour
{
    Vector3 ogTransform;

    void Start()
    {
        ogTransform = transform.position;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            transform.position = ogTransform;
        }
    }
}

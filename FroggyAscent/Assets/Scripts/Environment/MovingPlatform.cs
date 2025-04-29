using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    public float speed = 2f;
    public float moveDistance = 3f;
    public bool moveVertically = false;

    private Vector3 startingPosition;

    void Start()
    {
        startingPosition = transform.position;
    }

    void Update()
    {
        float movement = Mathf.PingPong(Time.time * speed, moveDistance) - (moveDistance / 2f);
        
        if (moveVertically)
        {
            transform.position = startingPosition + new Vector3(0f, movement, 0f);
        }
        else
        {
            transform.position = startingPosition + new Vector3(movement, 0f, 0f);
        }
    }
}
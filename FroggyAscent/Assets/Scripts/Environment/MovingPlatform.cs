using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    public float speed = 2f;
    public float moveDistance = 3f;

    private Vector3 startingPosition;

    void Start()
    {
        startingPosition = transform.position;
    }

    void Update()
    {
        float xMovement = Mathf.PingPong(Time.time * speed, moveDistance) - (moveDistance / 2f);
        transform.position = startingPosition + new Vector3(xMovement, 0f, 0f);
    }
}

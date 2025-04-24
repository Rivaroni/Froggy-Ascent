using UnityEngine;
using UnityEngine.UI;

public class ScrollBackground : MonoBehaviour
{
    public float speedX = -0.1f;
    public float speedY = 0.1f;
    
    private RawImage rawImage;

    void Awake()
    {
        rawImage = GetComponent<RawImage>();
        if (rawImage == null)
        {
            Debug.LogError("ScrollBackground script requires a RawImage component.");
        }
    }

    void Update()
    {
        if (rawImage != null)
        {
            Rect uvRect = rawImage.uvRect;
            uvRect.x += speedX * Time.unscaledDeltaTime;
            uvRect.y += speedY * Time.unscaledDeltaTime;
            rawImage.uvRect = uvRect;
        }
    }
}
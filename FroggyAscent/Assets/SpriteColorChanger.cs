using UnityEngine;

public class SpriteColorChanger : MonoBehaviour
{
    // Assign the SpriteRenderer you want to change in the Inspector.
    public SpriteRenderer targetSprite;

    // Set the new color in the Inspector.
    public Color newColor = Color.white;

    // This method can be hooked up to a UI Button's OnClick event.
    public void ChangeSpriteColor()
    {
        if (targetSprite != null)
        {
            targetSprite.color = newColor;
        }
        else
        {
            Debug.LogWarning("Target SpriteRenderer is not assigned in the Inspector.");
        }
    }
}

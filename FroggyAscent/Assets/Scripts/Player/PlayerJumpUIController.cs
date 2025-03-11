using UnityEngine;

public class PlayerJumpUIController : MonoBehaviour
{
    [Header("Jump UI")]
    public Transform canvasTransform;
    public GameObject arrowUp;
    public GameObject arrowLeft;
    public GameObject arrowRight;
    public RectTransform fillUp;
    public RectTransform fillLeft;
    public RectTransform fillRight;
    public float fillMinY = -89f;
    public float fillMaxY = 0f;
    
    [Header("Jump Force References")]
    public float minJumpForce = 5f;
    public float maxJumpForce = 20f;
    
  public void UpdateJumpArrows(bool isChargingJump, float horizontalInput, float currentJumpForce)
    {
        float normalizedCharge = Mathf.InverseLerp(minJumpForce, maxJumpForce, currentJumpForce);
        float fillY = Mathf.Lerp(fillMinY, fillMaxY, normalizedCharge);
        Vector2 newAnchoredPos = new Vector2(0, fillY);
        
        HideJumpArrows();
        
        if (isChargingJump)
        {
            if (Mathf.Abs(horizontalInput) < 0.1f)
            {
                arrowUp.SetActive(true);
                fillUp.anchoredPosition = newAnchoredPos;
            }
            else if (horizontalInput > 0)
            {
                arrowRight.SetActive(true);
                fillRight.anchoredPosition = newAnchoredPos;
            }
            else
            {
                arrowLeft.SetActive(true);
                fillLeft.anchoredPosition = newAnchoredPos;
            }
        }
    }
        
    public void HideJumpArrows()
    {
        arrowUp.SetActive(false);
        arrowLeft.SetActive(false);
        arrowRight.SetActive(false);
    }
    
    public void UpdateCanvasDirection(int direction)
    {
        if (canvasTransform != null)
        {
            canvasTransform.localScale = new Vector3(-Mathf.Sign(direction), canvasTransform.localScale.y, canvasTransform.localScale.z);
        }
    }
}
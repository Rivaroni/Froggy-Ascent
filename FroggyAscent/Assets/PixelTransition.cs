using UnityEngine;
using System.Collections;
using DG.Tweening;

public class PixelTransition : MonoBehaviour
{
    public GameObject pixelPrefab;
    public int rows = 30;
    public int columns = 50;
    public float fillSpeed = 0.01f;
    public Ease pixelEase = Ease.OutBack;
    public Ease reverseEase = Ease.InBack;
    public float scaleDuration = 0.2f;

    private RectTransform canvasRect;
    private GameObject[,] grid;

    void Start()
    {
        canvasRect = GetComponent<RectTransform>();
        grid = new GameObject[rows, columns];
    }

    public void StartTransition(System.Action onComplete)
    {
        StartCoroutine(DoPixelFillTransition(() =>
        {
            StartCoroutine(DoPixelReverseTransition(onComplete));
        }));
    }

IEnumerator DoPixelFillTransition(System.Action onFilled)
{
    float width = canvasRect.rect.width;
    float height = canvasRect.rect.height;
    float cellWidth = width / columns;
    float cellHeight = height / rows;

    float startX = -width / 2f + cellWidth / 2f;
    float startY = -height / 2f + cellHeight / 2f;

    // Create grid
    for (int y = 0; y < rows; y++)
    {
        for (int x = 0; x < columns; x++)
        {
            Vector2 pos = new Vector2(startX + x * cellWidth, startY + y * cellHeight);
            GameObject pixel = Instantiate(pixelPrefab, transform);
            RectTransform rect = pixel.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(cellWidth, cellHeight);
            rect.localScale = Vector3.zero;
            pixel.SetActive(false);
            grid[y, x] = pixel;
        }
    }

    // Manhattan distance from bottom-left corner
    int maxDistance = rows + columns - 2;

    for (int dist = 0; dist <= maxDistance; dist++)
    {
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                if (x + y == dist)
                {
                    GameObject pixel = grid[y, x];
                    pixel.SetActive(true);
                    pixel.transform.localScale = Vector3.zero;

                    pixel.transform.DOScale(Vector3.one, scaleDuration)
                        .SetEase(pixelEase);
                }
            }
        }

        yield return new WaitForSeconds(fillSpeed); // This creates the “chunky wave”
    }

    yield return new WaitForSeconds(0.3f);
    onFilled?.Invoke();
}


IEnumerator DoPixelReverseTransition(System.Action onComplete)
{
    int maxDistance = rows + columns - 2;

    for (int d = 0; d <= maxDistance; d++)
    {
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                if ((x + y) == d)
                {
                    GameObject pixel = grid[y, x];
                    pixel.transform.DOScale(Vector3.zero, scaleDuration).SetEase(reverseEase);
                }
            }
        }
        yield return new WaitForSeconds(fillSpeed);
    }

    yield return new WaitForSeconds(scaleDuration);
    onComplete?.Invoke();
}

}

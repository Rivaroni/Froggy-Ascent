using UnityEngine;
using System.Collections;
using DG.Tweening;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PixelTransition : MonoBehaviour
{
    public static PixelTransition Instance { get; private set; }

    public GameObject pixelPrefab;
    public int rows = 16;  
    public int columns = 16;
    public float fillSpeed = 0.01f;
    public Ease pixelEase = Ease.OutQuad;
    public Ease reverseEase = Ease.InQuad;
    public float scaleDuration = 0.15f;
    
    public Color baseColor = new Color(0.57f, 0.22f, 0.44f, 1f);
    
    public string sceneToLoad = "YourSceneName";
    
    private RectTransform canvasRect;
    private GameObject[,] grid;
    private bool isTransitioning = false;
    private GameObject transitionCanvas;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            
            transitionCanvas = new GameObject("TransitionCanvas");
            Canvas canvas = transitionCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;
            transitionCanvas.AddComponent<CanvasScaler>();
            transitionCanvas.AddComponent<GraphicRaycaster>();
            
            transform.SetParent(transitionCanvas.transform);
            DontDestroyOnLoad(transitionCanvas);
            
            canvasRect = GetComponent<RectTransform>();
            grid = new GameObject[rows, columns];
            
            Debug.Log("PixelTransition singleton initialized");
        }
        else
        {
            Debug.Log("Destroying duplicate PixelTransition");
            Destroy(gameObject);
        }
    }

    public void TransitionToScene(string sceneName)
    {
        if (isTransitioning)
        {
            Debug.Log("PixelTransition: Already transitioning, ignoring request to " + sceneName);
            return;
        }
        
        Debug.Log("PixelTransition: Transitioning to scene: " + sceneName);
        sceneToLoad = sceneName;
        StartTransition();
    }
    
    public void TransitionToSceneByIndex(int buildIndex)
    {
        try
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(buildIndex);
            if (!string.IsNullOrEmpty(scenePath))
            {
                string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
                TransitionToScene(sceneName);
            }
            else
            {
                Debug.LogError("PixelTransition: Invalid build index: " + buildIndex);
                TransitionToScene(SceneManager.GetActiveScene().name + buildIndex);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("PixelTransition: Error getting scene at index " + buildIndex + ": " + e.Message);
            if (buildIndex >= 0 && buildIndex < SceneManager.sceneCountInBuildSettings)
            {
                TransitionToScene("Level" + buildIndex);
            }
        }
    }
    
    public void StartTransition()
    {
        if (isTransitioning)
        {
            Debug.Log("PixelTransition: Already transitioning, ignoring request");
            return;
        }
        
        Debug.Log("PixelTransition: Starting transition to scene: " + sceneToLoad);
        isTransitioning = true;
        
        ClearGrid();
        
        StartCoroutine(FillScreenWithPixels(() => {
            StartCoroutine(LoadSceneAsync(() => {
                StartCoroutine(ShrinkPixels(() => {
                    isTransitioning = false;
                    Debug.Log("PixelTransition: Transition complete");
                }));
            }));
        }));
    }
    
    private void ClearGrid()
    {
        if (grid != null)
        {
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    if (grid[y, x] != null)
                    {
                        Destroy(grid[y, x]);
                        grid[y, x] = null;
                    }
                }
            }
        }
    }
    
    IEnumerator FillScreenWithPixels(System.Action onComplete)
    {
        float width = Screen.width;
        float height = Screen.height;
        float cellWidth = width / columns;
        float cellHeight = height / rows;

        float startX = -width / 2f + cellWidth / 2f;
        float startY = -height / 2f + cellHeight / 2f;
        
        Debug.Log($"PixelTransition: Creating grid with dimensions {columns}x{rows}");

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
                
                Image pixelImage = pixel.GetComponent<Image>();
                if (pixelImage != null)
                {
                    float distanceFactor = (float)(x + y) / (rows + columns - 2);
                    Color pixelColor = Color.Lerp(new Color(baseColor.r + 0.3f, baseColor.g + 0.3f, baseColor.b + 0.3f, 1f), baseColor, distanceFactor);
                    pixelImage.color = pixelColor;
                }
                
                pixel.SetActive(false);
                grid[y, x] = pixel;
            }
        }

        int maxDistance = rows + columns - 2;
        Debug.Log("PixelTransition: Starting fill animation");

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
                        pixel.transform.DOScale(Vector3.one, scaleDuration)
                            .SetEase(pixelEase);
                    }
                }
            }

            yield return new WaitForSeconds(fillSpeed);
        }
        
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                Image pixelImage = grid[y, x].GetComponent<Image>();
                if (pixelImage != null)
                {
                    pixelImage.DOColor(baseColor, 0.3f);
                }
            }
        }

        yield return new WaitForSeconds(0.2f);
        Debug.Log("PixelTransition: Fill animation complete");
        onComplete?.Invoke();
    }
    
    IEnumerator LoadSceneAsync(System.Action onComplete)
    {
        Debug.Log("PixelTransition: Loading scene: " + sceneToLoad);
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneToLoad);
        
        asyncLoad.allowSceneActivation = false;
        
        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }
        
        asyncLoad.allowSceneActivation = true;
        
        yield return null;
        
        Debug.Log("PixelTransition: Scene loaded successfully");
        onComplete?.Invoke();
    }
    
    IEnumerator ShrinkPixels(System.Action onComplete)
    {
        yield return new WaitForSeconds(0.2f);
        
        int maxDistance = rows + columns - 2;
        Debug.Log("PixelTransition: Starting reverse animation");

        for (int dist = 0; dist <= maxDistance; dist++)
        {
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    if (x + y == dist)
                    {
                        GameObject pixel = grid[y, x];
                        if (pixel != null && pixel.activeSelf)
                        {
                            float delayFactor = 0.05f * ((float)dist / maxDistance);
                            pixel.transform.DOScale(Vector3.zero, scaleDuration)
                                .SetEase(reverseEase)
                                .SetDelay(delayFactor)
                                .OnComplete(() => pixel.SetActive(false));
                        }
                    }
                }
            }
            
            yield return new WaitForSeconds(fillSpeed);
        }

        yield return new WaitForSeconds(scaleDuration);
        Debug.Log("PixelTransition: Reverse animation complete, cleaning up");
        
        ClearGrid();
        onComplete?.Invoke();
    }
    
    public bool IsTransitioning()
    {
        return isTransitioning;
    }
}
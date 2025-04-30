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
    public Color lightColor = new Color(0.77f, 0.42f, 0.64f, 1f);
    public Color accentColor = new Color(0.9f, 0.8f, 0.2f, 1f);
    
    [Range(0f, 1f)]
    public float timingVariation = 0.3f;
    public bool useCheckeredPattern = true;
    public bool useWaveEffect = true;
    public float waveSpeed = 0.015f;
    
    public string sceneToLoad = "YourSceneName";
    
    [Header("Audio")]
    public bool playSoundEffects = true;
    public float minPitch = 0.8f;
    public float maxPitch = 1.2f;
    public float volumeMultiplier = 0.5f;
    public bool usePositionalPitch = true;
    
    [Header("Audio Improvements")]
    public float soundCooldown = 0.02f;
    public int maxSimultaneousSounds = 2;
    public float maxVolume = 0.3f;
    private float lastSoundTime = 0f;
    private int activeSounds = 0;
    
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
            
            RectTransform rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.sizeDelta = Vector2.zero;
                rectTransform.anchoredPosition = Vector2.zero;
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void TransitionToScene(string sceneName)
    {
        if (isTransitioning)
        {
            return;
        }
        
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
            return;
        }
        
        isTransitioning = true;
        
        ClearGrid();
        
        StartCoroutine(FillScreenWithPixels(() => {
            StartCoroutine(DiagonalWaveEffect(() => {
                StartCoroutine(LoadSceneAsync(() => {
                    StartCoroutine(ShrinkPixels(() => {
                        isTransitioning = false;
                    }));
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

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                Vector2 pos = new Vector2(startX + x * cellWidth, startY + y * cellHeight);
                GameObject pixel = Instantiate(pixelPrefab, transform);
                RectTransform rect = pixel.GetComponent<RectTransform>();
                rect.anchoredPosition = pos;
                rect.sizeDelta = new Vector2(cellWidth * 1.05f, cellHeight * 1.05f);
                rect.localScale = Vector3.zero;
                
                Image pixelImage = pixel.GetComponent<Image>();
                if (pixelImage != null)
                {
                    float distanceFactor = (float)(x + y) / (rows + columns - 2);
                    Color basePixelColor = Color.Lerp(lightColor, baseColor, distanceFactor);
                    
                    if (useCheckeredPattern)
                    {
                        bool isCheckerTile = (x % 2 == 0 && y % 2 == 0) || (x % 2 == 1 && y % 2 == 1);
                        if (!isCheckerTile)
                        {
                            basePixelColor = new Color(
                                basePixelColor.r * 0.8f,
                                basePixelColor.g * 0.8f,
                                basePixelColor.b * 0.8f,
                                basePixelColor.a
                            );
                        }
                    }
                    
                    pixelImage.color = basePixelColor;
                }
                
                pixel.SetActive(false);
                grid[y, x] = pixel;
            }
        }

        int maxDistance = rows + columns - 2;

        for (int dist = 0; dist <= maxDistance; dist++)
        {
            float randomDelay = fillSpeed * (1f + Random.Range(-timingVariation, timingVariation));
            
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    if (x + y == dist)
                    {
                        GameObject pixel = grid[y, x];
                        pixel.SetActive(true);
                        
                        float randomDuration = scaleDuration * (1f + Random.Range(-timingVariation, timingVariation));
                        pixel.transform.DOScale(Vector3.one, randomDuration)
                            .SetEase(pixelEase);
                        
                        if (playSoundEffects && AudioManager.Instance != null)
                        {
                            if (Time.time - lastSoundTime > soundCooldown && 
                                activeSounds < maxSimultaneousSounds && 
                                (dist % 5 == 0 || dist == 0 || dist == maxDistance))
                            {
                                float pitch = usePositionalPitch ? 
                                    Mathf.Lerp(minPitch, maxPitch, (float)dist / maxDistance) : 
                                    Random.Range(minPitch, maxPitch);
                                    
                                float volume = maxVolume * Random.Range(0.6f, 1.0f);
                                
                                lastSoundTime = Time.time;
                                activeSounds++;
                                
                                AudioManager.Instance.PlaySFXPitch("pixelBlock", volume, pitch, pitch);
                                
                                StartCoroutine(ReduceActiveSoundsAfterDelay(0.15f));
                            }
                        }
                    }
                }
            }

            yield return new WaitForSeconds(randomDelay);
        }
        
        yield return new WaitForSeconds(0.2f);
        onComplete?.Invoke();
    }
    
    IEnumerator DiagonalWaveEffect(System.Action onComplete)
    {
        if (!useWaveEffect)
        {
            onComplete?.Invoke();
            yield break;
        }

        if (playSoundEffects && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX("swipeLoad", 0.2f);
        }
        
        Color[,] originalColors = new Color[rows, columns];
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                Image pixelImage = grid[y, x]?.GetComponent<Image>();
                if (pixelImage != null)
                {
                    originalColors[y, x] = pixelImage.color;
                }
            }
        }
        
        Color waveColor = accentColor;
        int maxDistance = rows + columns - 2;
        int waveWidth = 4;
        
        for (int i = -waveWidth; i <= maxDistance + waveWidth; i++)
        {
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    int cellDiagonal = x + y;
                    Image pixelImage = grid[y, x]?.GetComponent<Image>();
                    
                    if (pixelImage == null) continue;
                    
                    if (cellDiagonal >= i - waveWidth && cellDiagonal <= i)
                    {
                        float intensity = 1.0f - ((float)(i - cellDiagonal) / waveWidth);
                        
                        bool isCheckerTile = (x % 2 == 0 && y % 2 == 0) || (x % 2 == 1 && y % 2 == 1);
                        Color targetColor = isCheckerTile ? 
                            Color.Lerp(originalColors[y, x], waveColor, intensity * 0.9f) : 
                            Color.Lerp(originalColors[y, x], new Color(waveColor.r * 0.7f, waveColor.g * 0.7f, waveColor.b * 0.7f), intensity * 0.9f);
                        
                        pixelImage.color = targetColor;
                    }
                    else if (cellDiagonal < i - waveWidth)
                    {
                        pixelImage.color = originalColors[y, x];
                    }
                }
            }
            
            yield return new WaitForSeconds(waveSpeed);
        }
        
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                Image pixelImage = grid[y, x]?.GetComponent<Image>();
                if (pixelImage != null)
                {
                    pixelImage.color = originalColors[y, x];
                }
            }
        }
        
        yield return new WaitForSeconds(0.1f);
        onComplete?.Invoke();
    }
    
    IEnumerator LoadSceneAsync(System.Action onComplete)
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneToLoad);
        
        asyncLoad.allowSceneActivation = false;
        
        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }
        
        asyncLoad.allowSceneActivation = true;
        
        yield return null;
        
        onComplete?.Invoke();
    }
    
    IEnumerator ShrinkPixels(System.Action onComplete)
    {
        yield return new WaitForSeconds(0.2f);
        
        int maxDistance = rows + columns - 2;

        for (int dist = 0; dist <= maxDistance; dist++)
        {
            float randomDelay = fillSpeed * (1f + Random.Range(-timingVariation, timingVariation));
            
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
                            float randomDuration = scaleDuration * (1f + Random.Range(-timingVariation, timingVariation));
                            
                            pixel.transform.DOScale(Vector3.zero, randomDuration)
                                .SetEase(reverseEase)
                                .SetDelay(delayFactor)
                                .OnComplete(() => pixel.SetActive(false));
                            
                            if (playSoundEffects && AudioManager.Instance != null)
                            {
                                if (Time.time - lastSoundTime > soundCooldown && 
                                    activeSounds < maxSimultaneousSounds && 
                                    (dist % 5 == 0 || dist == 0 || dist == maxDistance))
                                {
                                    float pitch = usePositionalPitch ? 
                                        Mathf.Lerp(maxPitch, minPitch, (float)dist / maxDistance) : 
                                        Random.Range(minPitch, maxPitch);
                                        
                                    float volume = maxVolume * Random.Range(0.6f, 1.0f);
                                    
                                    lastSoundTime = Time.time;
                                    activeSounds++;
                                    
                                    AudioManager.Instance.PlaySFXPitch("pixelBlock", volume, pitch, pitch);
                                    
                                    StartCoroutine(ReduceActiveSoundsAfterDelay(0.15f));
                                }
                            }
                        }
                    }
                }
            }
            
            yield return new WaitForSeconds(randomDelay);
        }

        yield return new WaitForSeconds(scaleDuration);
        
        ClearGrid();
        onComplete?.Invoke();
    }
    
    private IEnumerator ReduceActiveSoundsAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        activeSounds--;
        activeSounds = Mathf.Max(0, activeSounds);
    }
    
    public bool IsTransitioning()
    {
        return isTransitioning;
    }
}
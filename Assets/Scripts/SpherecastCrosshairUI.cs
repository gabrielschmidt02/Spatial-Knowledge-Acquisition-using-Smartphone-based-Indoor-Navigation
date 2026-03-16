using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Small round "Overwatch-like" crosshair (ring + optional dot) inside your existing Canvas.
/// - Auto-finds a Canvas under the same root as this script (e.g., StudySessionUI hierarchy)
/// - Builds UI at runtime (no prefab/sprites needed)
/// - Optional toggle and "only while StudySession running"
/// Attach to the same GameObject as StudySessionUI (your DontDestroy StudySession root).
/// </summary>
public class SpherecastCrosshairUI : MonoBehaviour
{
    [Header("Canvas hookup (leave empty to auto-find)")]
    [SerializeField] private Canvas targetCanvas;

    [Header("Visibility")]
    [SerializeField] private bool visible = true;

    [Tooltip("If true, crosshair is only shown while StudySession is running.")]
    [SerializeField] private bool onlyWhileSessionRunning = false;

    [Tooltip("Editor/Desktop toggle key. On Android this usually does nothing.")]
    [SerializeField] private KeyCode toggleKey = KeyCode.C;

    [Header("Overwatch-like crosshair")]
    [Tooltip("Outer diameter of the ring in pixels.")]
    [SerializeField] private float ringDiameterPx = 18f;

    [Tooltip("Thickness of the ring stroke in pixels.")]
    [SerializeField] private float ringThicknessPx = 2f;

    [Tooltip("Show a small center dot.")]
    [SerializeField] private bool showCenterDot = true;

    [Tooltip("Diameter of the center dot in pixels.")]
    [SerializeField] private float dotDiameterPx = 3.5f;

    [Tooltip("Tint color (alpha controls opacity).")]
    [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.85f);

    [Header("Advanced")]
    [SerializeField] private string rootName = "SpherecastCrosshair";

    [Tooltip("Texture resolution for generated sprites (higher = smoother, slightly more memory).")]
    [SerializeField] private int textureSize = 64;

    private RectTransform root;
    private Image ringImage;
    private Image dotImage;

    private Sprite ringSprite;
    private Sprite dotSprite;

    private void Awake()
    {
        EnsureCanvas();
        BuildIfMissing();
        ApplyAll();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureCanvas();
        BuildIfMissing();
        ApplyAll();
    }

    private void Update()
    {
        if (toggleKey != KeyCode.None && Input.GetKeyDown(toggleKey))
            ToggleVisible();

        if (onlyWhileSessionRunning)
        {
            bool shouldShow = visible && (StudySession.Instance != null && StudySession.Instance.IsRunning);
            SetActiveInternal(shouldShow);
        }
    }

    public void SetVisible(bool v)
    {
        visible = v;
        ApplyVisibility();
    }

    public void ToggleVisible()
    {
        visible = !visible;
        ApplyVisibility();
    }

    private void ApplyVisibility()
    {
        if (onlyWhileSessionRunning)
        {
            bool shouldShow = visible && (StudySession.Instance != null && StudySession.Instance.IsRunning);
            SetActiveInternal(shouldShow);
        }
        else
        {
            SetActiveInternal(visible);
        }
    }

    private void EnsureCanvas()
    {
        if (targetCanvas != null) return;

        // Find a Canvas in this hierarchy (fits your existing UI structure)
        targetCanvas = GetComponentInChildren<Canvas>(true);

        if (targetCanvas == null)
        {
            Debug.LogError("[SpherecastCrosshairUI] No Canvas found in children. Assign targetCanvas in Inspector.");
            enabled = false;
        }
    }

    private void BuildIfMissing()
    {
        if (!enabled || targetCanvas == null) return;

        // Already exists?
        Transform existing = targetCanvas.transform.Find(rootName);
        if (existing != null)
        {
            root = existing.GetComponent<RectTransform>();
            ringImage = root.Find("Ring")?.GetComponent<Image>();
            dotImage = root.Find("Dot")?.GetComponent<Image>();
            return;
        }

        // Root
        GameObject rootGO = new GameObject(rootName, typeof(RectTransform));
        rootGO.transform.SetParent(targetCanvas.transform, false);

        root = rootGO.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(ringDiameterPx, ringDiameterPx);

        ringImage = CreateImageChild("Ring", root);
        dotImage = CreateImageChild("Dot", root);
    }

    private Image CreateImageChild(string name, RectTransform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;

        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.color = color;
        img.type = Image.Type.Simple;

        return img;
    }

    private void ApplyAll()
    {
        EnsureSprites();
        ApplySprites();
        ApplyLayout();
        ApplyColor();
        ApplyVisibility();
    }

    private void ApplyColor()
    {
        if (ringImage) ringImage.color = color;
        if (dotImage) dotImage.color = color;
    }

    private void ApplySprites()
    {
        if (ringImage) ringImage.sprite = ringSprite;
        if (dotImage) dotImage.sprite = dotSprite;
    }

    private void ApplyLayout()
    {
        if (root == null) return;

        ringDiameterPx = Mathf.Max(2f, ringDiameterPx);
        ringThicknessPx = Mathf.Clamp(ringThicknessPx, 1f, ringDiameterPx * 0.5f);
        dotDiameterPx = Mathf.Max(1f, dotDiameterPx);

        root.sizeDelta = new Vector2(ringDiameterPx, ringDiameterPx);

        if (ringImage)
            ringImage.rectTransform.sizeDelta = new Vector2(ringDiameterPx, ringDiameterPx);

        if (dotImage)
        {
            dotImage.gameObject.SetActive(showCenterDot);
            dotImage.rectTransform.sizeDelta = new Vector2(dotDiameterPx, dotDiameterPx);
        }

        // regenerate sprites if parameters changed materially
        EnsureSprites(force: true);
        ApplySprites();
    }

    private void SetActiveInternal(bool active)
    {
        if (root != null && root.gameObject.activeSelf != active)
            root.gameObject.SetActive(active);
    }

    private void EnsureSprites(bool force = false)
    {
        int size = Mathf.Clamp(textureSize, 32, 256);

        // Recreate if missing or forced
        if (force || ringSprite == null)
        {
            if (ringSprite != null) Destroy(ringSprite);
            ringSprite = CreateRingSprite(size, ringThicknessPx / ringDiameterPx);
        }

        if (force || dotSprite == null)
        {
            if (dotSprite != null) Destroy(dotSprite);
            dotSprite = CreateDotSprite(size);
        }
    }

    /// <summary>
    /// thicknessNormalized: ring stroke thickness relative to diameter (0..0.5)
    /// </summary>
    private Sprite CreateRingSprite(int texSize, float thicknessNormalized)
    {
        // White ring with alpha, tinted by Image.color
        Texture2D tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float cx = (texSize - 1) * 0.5f;
        float cy = (texSize - 1) * 0.5f;

        float outerR = texSize * 0.5f * 0.95f; // leave small margin
        float thickness = Mathf.Clamp(thicknessNormalized, 0.01f, 0.49f) * (outerR * 2f);
        float innerR = Mathf.Max(0f, outerR - thickness);

        // Simple 1px antialias
        float aa = 1.2f;

        Color32 on = new Color32(255, 255, 255, 255);
        Color32 off = new Color32(255, 255, 255, 0);

        for (int y = 0; y < texSize; y++)
        {
            for (int x = 0; x < texSize; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                // alpha based on being between innerR and outerR, with soft edges
                float aOuter = SmoothStep(outerR + aa, outerR - aa, d);
                float aInner = SmoothStep(innerR - aa, innerR + aa, d);
                float a = Mathf.Clamp01(aOuter * aInner);

                if (a <= 0.001f)
                {
                    tex.SetPixel(x, y, off);
                }
                else
                {
                    byte alpha = (byte)Mathf.RoundToInt(a * 255f);
                    tex.SetPixel(x, y, new Color32(255, 255, 255, alpha));
                }
            }
        }

        tex.Apply(false, true);

        return Sprite.Create(tex, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateDotSprite(int texSize)
    {
        Texture2D tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float cx = (texSize - 1) * 0.5f;
        float cy = (texSize - 1) * 0.5f;
        float r = texSize * 0.5f * 0.9f;

        float aa = 1.2f;

        for (int y = 0; y < texSize; y++)
        {
            for (int x = 0; x < texSize; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                float a = SmoothStep(r + aa, r - aa, d);
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f);
                tex.SetPixel(x, y, new Color32(255, 255, 255, alpha));
            }
        }

        tex.Apply(false, true);

        return Sprite.Create(tex, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f);
    }

    // SmoothStep between two edges (note: reversed edges supported)
    private float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.InverseLerp(edge0, edge1, x);
        return t * t * (3f - 2f * t);
    }
}

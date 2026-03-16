using UnityEngine;

[DisallowMultipleComponent]
public class LandmarkScaler : MonoBehaviour
{
    public Camera mainCamera;

    [Header("Perception (guideline-based)")]
    [Tooltip("Target visual angle in degrees. Icons typically 3..6 degrees. Text needs more if it must be readable fast.")]
    public float targetAngularSizeDeg = 4.5f;

    [Tooltip("Clamp distance to avoid spikes when camera is extremely close.")]
    public float minDistance = 0.35f;

    [Header("When scaling should apply")]
    [Tooltip("Below this distance, keep a minimum size (NOT base scale).")]
    public float scaleStartDistance = 0.7f;

    [Tooltip("At/above this distance, use full angular-size scaling.")]
    public float scaleFullDistance = 2.5f;

    [Header("Scale limits")]
    public float minScale = 0.4f;
    public float maxScale = 1.2f;

    [Header("Smoothing")]
    [Tooltip("0 = no smoothing. Higher = smoother (typical 8..20).")]
    public float smoothing = 12f;

    [Header("Size reference")]
    [Tooltip("If true, use a stable geometry height as reference (Mesh/Sprite preferred). Recommended.")]
    public bool useRendererHeight = true;

    [Tooltip("Fallback reference height in meters/units if no suitable geometry exists.")]
    public float fallbackReferenceHeight = 0.25f;

    [Header("Advanced (optional)")]
    [Tooltip("If true, recompute reference height when the component is enabled (useful if the visual changes at runtime).")]
    public bool recomputeReferenceOnEnable = false;

    [Tooltip("If true, inside scaleStartDistance hold the MINIMUM size (factor at scaleStartDistance), instead of reverting to base scale=1.")]
    public bool holdMinimumInsideStartDistance = true;

    private Vector3 baseLocalScale;
    private float referenceHeightUnscaled; // height in world units if this transform had scale factor 1
    private float currentFactor = 1f;

    private void Awake()
    {
        ResolveCamera();
        baseLocalScale = transform.localScale;
        RecomputeReferenceHeight();
        currentFactor = 1f;
    }

    private void OnEnable()
    {
        if (recomputeReferenceOnEnable)
        {
            baseLocalScale = transform.localScale;
            RecomputeReferenceHeight();
            currentFactor = 1f;
        }
    }

    private void ResolveCamera()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogWarning("[LandmarkScaler] No camera found.");
            enabled = false;
        }
    }

    private void RecomputeReferenceHeight()
    {
        referenceHeightUnscaled = ComputeReferenceHeightAtFactor1();
        if (referenceHeightUnscaled <= 1e-5f)
            referenceHeightUnscaled = Mathf.Max(1e-4f, fallbackReferenceHeight);
    }

    private float ComputeReferenceHeightAtFactor1()
    {
        if (!useRendererHeight) return fallbackReferenceHeight;

        float rootLossyY = Mathf.Abs(transform.lossyScale.y);
        if (rootLossyY <= 1e-6f) rootLossyY = 1f;

        // Prefer stable local-space bounds (Mesh/Sprite) and normalize by root scaling.
        var sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            float localY = sr.sprite.bounds.size.y;
            float childLossyY = Mathf.Abs(sr.transform.lossyScale.y);
            return Mathf.Max(1e-6f, localY * (childLossyY / rootLossyY));
        }

        var mf = GetComponentInChildren<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            float localY = mf.sharedMesh.bounds.size.y;
            float childLossyY = Mathf.Abs(mf.transform.lossyScale.y);
            return Mathf.Max(1e-6f, localY * (childLossyY / rootLossyY));
        }

        var smr = GetComponentInChildren<SkinnedMeshRenderer>();
        if (smr != null && smr.sharedMesh != null)
        {
            float localY = smr.sharedMesh.bounds.size.y;
            float childLossyY = Mathf.Abs(smr.transform.lossyScale.y);
            return Mathf.Max(1e-6f, localY * (childLossyY / rootLossyY));
        }

        // Last resort (can fluctuate with rotation/AABB)
        var rend = GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            float worldY = rend.bounds.size.y;
            return Mathf.Max(1e-6f, worldY / rootLossyY);
        }

        return fallbackReferenceHeight;
    }

    private float DesiredWorldHeightAtDistance(float distance)
    {
        float angRad = Mathf.Max(0.001f, targetAngularSizeDeg) * Mathf.Deg2Rad;
        return 2f * Mathf.Tan(angRad * 0.5f) * distance;
    }

    private void LateUpdate()
    {
        if (!enabled) return;
        if (mainCamera == null) ResolveCamera();
        if (mainCamera == null) return;

        float dReal = Vector3.Distance(transform.position, mainCamera.transform.position);
        float dClamped = Mathf.Max(dReal, minDistance);

        float refH = Mathf.Max(1e-6f, referenceHeightUnscaled);

        // Angular scaling factor at current distance (clamped)
        float rawFactor = DesiredWorldHeightAtDistance(dClamped) / refH;
        float clampedRaw = Mathf.Clamp(rawFactor, minScale, maxScale);

        // Minimum factor to hold inside scaleStartDistance: use factor at start distance (and minDistance)
        float startDist = Mathf.Max(0f, scaleStartDistance);
        float holdDist = Mathf.Max(minDistance, startDist);
        float rawAtStart = DesiredWorldHeightAtDistance(holdDist) / refH;
        float minHoldFactor = Mathf.Clamp(rawAtStart, minScale, maxScale);

        float targetFactor;

        if (holdMinimumInsideStartDistance && dReal <= startDist)
        {
            // Key fix: no revert to base=1, hold minimum size instead.
            targetFactor = minHoldFactor;
        }
        else
        {
            float t;
            if (scaleFullDistance > scaleStartDistance)
                t = Mathf.InverseLerp(scaleStartDistance, scaleFullDistance, dClamped);
            else
                t = dClamped >= scaleStartDistance ? 1f : 0f;

            // Blend from minimum-hold factor to angular factor.
            targetFactor = Mathf.Lerp(minHoldFactor, clampedRaw, t);
        }

        // Smooth on scalar factor
        if (smoothing <= 0f)
        {
            currentFactor = targetFactor;
        }
        else
        {
            float a = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            currentFactor = Mathf.Lerp(currentFactor, targetFactor, a);
        }

        transform.localScale = baseLocalScale * currentFactor;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        targetAngularSizeDeg = Mathf.Max(0.1f, targetAngularSizeDeg);
        minDistance = Mathf.Max(0.001f, minDistance);
        fallbackReferenceHeight = Mathf.Max(1e-4f, fallbackReferenceHeight);

        minScale = Mathf.Max(0f, minScale);
        maxScale = Mathf.Max(0f, maxScale);
        if (maxScale < minScale)
        {
            float tmp = maxScale;
            maxScale = minScale;
            minScale = tmp;
        }

        if (!Application.isPlaying)
        {
            baseLocalScale = transform.localScale;
            RecomputeReferenceHeight();
            currentFactor = 1f;
        }
    }
#endif
}

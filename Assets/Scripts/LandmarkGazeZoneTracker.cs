using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LandmarkGazeZoneTracker : MonoBehaviour, IStudySessionModule
{
    public enum GazeSelectionMode
    {
        SphereCast,
        BoxCast,
        ScreenWindow
    }

    public enum CloseGateBypassMode
    {
        SkipAll,                 // komplett kein Gate im Nahbereich (kann sich "riesig" anfuehlen)
        SkipCenterWindowOnly,    // im Nahbereich: nur Center-Window Check aus, aber "on screen" bleibt
        SkipLineOfSightOnly      // im Nahbereich: nur Occlusion Check aus, Center-Window bleibt
    }

    [Header("Camera")]
    [Tooltip("Wenn leer: nimmt pro Szene Camera.main; Fallback: Name.")]
    public Camera mainCam;
    public string fallbackCameraObjectName = "ARCamera";

    [Header("Selection Mode")]
    public GazeSelectionMode selectionMode = GazeSelectionMode.BoxCast;

    [Header("Screen Window (center % of screen, separate X/Y)")]
    [Tooltip("Anteil der Screen-Breite um die Mitte, in dem ein Landmark als gesehen gilt. 0.6 = mittlere 60% (links/rechts).")]
    [Range(0.1f, 1f)]
    public float screenWindowPercentX = 0.6f;

    [Tooltip("Anteil der Screen-Hoehe um die Mitte, in dem ein Landmark als gesehen gilt. 0.6 = mittlere 60% (oben/unten).")]
    [Range(0.1f, 1f)]
    public float screenWindowPercentY = 0.6f;

    [Tooltip("Wenn true: Landmark zaehlt nur, wenn ein Raycast dorthin auch wirklich dieses Landmark trifft (keine Occlusion).")]
    public bool screenWindowRequiresLineOfSight = true;

    [Tooltip("Wenn true: nutzt Renderer.bounds.center als Fokuspunkt (stabiler als transform.position).")]
    public bool screenWindowUseRendererBoundsCenter = true;

    [Header("Casts: Viewport gate (gegen seitliches Tracking)")]
    [Tooltip("Wenn true: Nach Sphere/BoxCast wird zusaetzlich per WorldToViewportPoint gefiltert. Sonst kann BoxCast off-screen Dinge treffen.")]
    public bool requireViewportGateForCasts = true;

    [Tooltip("Wenn true: Gate verlangt nicht nur 'auf Screen', sondern auch innerhalb des Center-Windows (mit X/Y getrennt).")]
    public bool viewportGateUsesCenterWindow = true;

    [Tooltip("Wenn true: Gate verlangt zusaetzlich freie Sicht per Raycast (Occlusion-Check).")]
    public bool viewportGateRequiresLineOfSight = true;

    [Header("Viewport Gate: bypass when close (optional)")]
    [Tooltip("Wenn true: bei nahen Treffern wird das Viewport-Gate teilweise/komplett uebersprungen (je nach Mode).")]
    public bool disableViewportGateWhenClose = true;

    [Tooltip("Wenn Hit-Distanz <= diesem Wert, wird das Gate (teilweise) gelockert.")]
    public float disableViewportGateBelowDistance = 1.0f;

    [Tooltip("Welche Distanz soll fuer den Close-Check genutzt werden? true = Physics-Hit-Distanz, false = Distanz zur Landmark-Focus-Position.")]
    public bool closeCheckUsesHitDistance = true;

    [Tooltip("Was soll im Nahbereich uebersprungen werden? Empfohlen: SkipCenterWindowOnly (verhindert riesige Off-Screen Treffer).")]
    public CloseGateBypassMode closeGateBypassMode = CloseGateBypassMode.SkipCenterWindowOnly;

    [Header("Cast Window sizing (separate X/Y)")]
    [Tooltip("Wenn > 0: benutzt diesen Wert statt screenWindowPercentX fuer Cast-Groesse in X.")]
    [Range(-1f, 1f)]
    public float castWindowPercentOverrideX = -1f; // -1 => use screenWindowPercentX

    [Tooltip("Wenn > 0: benutzt diesen Wert statt screenWindowPercentY fuer Cast-Groesse in Y.")]
    [Range(-1f, 1f)]
    public float castWindowPercentOverrideY = -1f; // -1 => use screenWindowPercentY

    [Tooltip("Wenn true: Cast-Querschnitt wird so berechnet, als ob die Fensterbreite/-hoehe am maxDistance gilt (robust in der Weite).")]
    public bool castSizeUsesMaxDistance = true;

    [Tooltip("Wenn castSizeUsesMaxDistance=false: Referenzdistanz fuer die Groessenberechnung.")]
    public float castReferenceDistance = 5f;

    public float castMinRefDistance = 1f;
    public float castMaxRefDistance = 50f;

    [Tooltip("Wenn true: SphereRadius deckt die Ecken des Screen-Rechtecks ab (groesser). Wenn false: naeherungsweise max(halfW,halfH).")]
    public bool sphereCoversCorners = true;

    [Tooltip("Clamp fuer berechneten SphereRadius (Units).")]
    public float minComputedSphereRadius = 0.02f;
    public float maxComputedSphereRadius = 2.0f;

    [Tooltip("Clamp fuer berechnete Box Half-Extents (X=halfWidth, Y=halfHeight).")]
    public Vector2 minBoxHalfExtents = new Vector2(0.02f, 0.02f);
    public Vector2 maxBoxHalfExtents = new Vector2(2.0f, 2.0f);

    [Tooltip("Tiefe (half extent Z) der Box am Startpunkt. Klein halten, sonst startet die Box in dir drin.")]
    public float boxHalfDepth = 0.05f;

    [Header("Legacy (fixed SphereCast radius)")]
    [Tooltip("Fixed SphereCast radius (used when useComputedCastSize=false)")]
    public float sphereRadius = 0.05f;

    [Tooltip("Wenn true: nutzt computed cast size (aus FOV + window percents). Wenn false: nutzt sphereRadius fuer SphereCast; BoxCast nutzt trotzdem computed extents.")]
    public bool useComputedCastSize = true;

    [Header("Zone gating")]
    [Tooltip("If true: only track landmarks when at least one zone is active.")]
    public bool requireZoneToTrack = true;

    [Tooltip("Distance wenn NICHT in Zone")]
    public float normalDistance = 5f;

    [Tooltip("Distance wenn in Zone (oder mehrere Zonen)")]
    public float inZoneDistance = 50f;

    [Tooltip("Welche Layer ueberhaupt getroffen werden duerfen (z.B. Default + Landmark, aber NICHT Invisible).")]
    public LayerMask gazeMask = ~0;

    public QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

    [Header("Landmark Filter")]
    public string landmarkTag = "Landmark";

    [Header("Tracking")]
    [Tooltip("Erst wenn man gazeThresholdSeconds lang stabil dasselbe Landmark trifft, beginnt das Zaehlen.")]
    public float gazeThresholdSeconds = 0.2f;

    [Tooltip("Nur tracken, wenn der erste Hit ein Landmark ist (oder Child).")]
    public bool trackOnlyIfHitIsLandmark = true;

    [Tooltip("Wenn true: bei Treffer auf Child wird Landmark-Root ueber Parents gesucht.")]
    public bool allowLandmarkRootViaParents = true;

    [Header("Fallback (angle-based)")]
    [Tooltip("If selection finds nothing, pick closest landmark by view angle (within threshold).")]
    public bool enableAngleFallback = true;

    [Tooltip("Max view angle (degrees) for fallback selection. Typical: 4..8")]
    public float fallbackMaxAngleDeg = 6f;

    [Tooltip("If true, fallback only considers allowed landmarks (zones).")]
    public bool fallbackRespectsZones = true;

    [Tooltip("Max distance for fallback (uses same maxDistance as cast).")]
    public bool fallbackUsesMaxDistance = true;

    [Header("UI Debug")]
    public bool showUiDebug = true;
    [Tooltip("UI zeigt NUR den Landmark-Namen (oder '-')")]
    public bool uiOnlyLandmarkName = true;
    public Text uiText;
    public TextMeshProUGUI uiTmpText;

    [Header("Debug Logs")]
    public bool debugEnabled = true;
    public int debugEveryNFrames = 10;

    [Header("CSV Output")]
    public string csvFileNameOverride = ""; // leer => participant_gaze.csv

    // runtime
    private readonly HashSet<LandmarkGazeZone> activeZones = new HashSet<LandmarkGazeZone>();
    private readonly List<Transform> cachedLandmarkRoots = new List<Transform>();

    private int frame;
    private bool sessionRunning;

    private string currentSceneName = "-";

    // Threshold state
    private Transform pendingLandmark;
    private float pendingTime;
    private Transform currentTrackingLandmark;
    private string lastDecision = "-";

    // Hit debug
    private bool lastHadHit;
    private string lastHitName = "-";
    private string lastHitTag = "-";
    private string lastHitLayer = "-";
    private bool lastHitIsTrigger;
    private float lastHitDistance = -1f;

    // Aggregation: Scene -> LandmarkName -> seconds
    private readonly Dictionary<string, Dictionary<string, float>> durationsByScene =
        new Dictionary<string, Dictionary<string, float>>();

    private void OnEnable()
    {
        if (StudySession.Instance != null) StudySession.Instance.RegisterModule(this);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        if (StudySession.Instance != null) StudySession.Instance.UnregisterModule(this);
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        ResolveCamera();
        currentSceneName = SceneManager.GetActiveScene().name;
        RefreshLandmarkCache();
        SetUi("-");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        currentSceneName = scene.name;
        mainCam = null;
        ResolveCamera();

        RefreshLandmarkCache();
        ResetThresholdState();
        ResetHitDebug();
        SetUi("-");
    }

    public void OnSessionStart(StudySession session)
    {
        sessionRunning = true;
        durationsByScene.Clear();
        RefreshLandmarkCache();
        ResetThresholdState();
        ResetHitDebug();
        SetUi("-");
        if (debugEnabled) Debug.Log("[LandmarkGazeZoneTracker] Session START");
    }

    public void OnSessionStop(StudySession session)
    {
        sessionRunning = false;
        SaveCsv("STOP", session);
        if (debugEnabled) Debug.Log("[LandmarkGazeZoneTracker] Session STOP");
    }

    private void LateUpdate()
    {
        frame++;

        if (!sessionRunning || StudySession.Instance == null || !StudySession.Instance.IsRunning)
            return;

        if (mainCam == null) ResolveCamera();
        if (mainCam == null) return;

        currentSceneName = SceneManager.GetActiveScene().name;

        float maxDistance = (activeZones.Count > 0) ? inZoneDistance : normalDistance;
        HashSet<GameObject> allowed = CollectAllowedLandmarks();

        if (requireZoneToTrack && activeZones.Count == 0)
        {
            lastDecision = "No active zone (tracking disabled)";
            ResetThresholdState();
            ResetHitDebug();
            SetUi("-");
            LogMaybe(false, null, maxDistance, -1f, Vector3.zero);
            return;
        }

        ResetHitDebug();

        Transform candidateLandmark = null;
        string candidateName = null;
        float usedSphereRadius = -1f;
        Vector3 usedBoxHalfExtents = Vector3.zero;

        if (selectionMode == GazeSelectionMode.ScreenWindow)
        {
            candidateLandmark = FindBestLandmarkInScreenWindow(allowed, maxDistance);
            candidateName = candidateLandmark != null ? candidateLandmark.name : null;
        }
        else if (selectionMode == GazeSelectionMode.SphereCast)
        {
            usedSphereRadius = GetSphereRadiusForWindow(maxDistance);
            candidateLandmark = TryGetCandidateBySphereCast(allowed, maxDistance, usedSphereRadius, out candidateName);
        }
        else // BoxCast
        {
            usedBoxHalfExtents = GetBoxHalfExtentsForWindow(maxDistance);
            candidateLandmark = TryGetCandidateByBoxCast(allowed, maxDistance, usedBoxHalfExtents, out candidateName);
        }

        if (candidateLandmark == null && enableAngleFallback)
        {
            Transform fb = FindBestLandmarkByAngle(allowed, maxDistance);
            if (fb != null)
            {
                candidateLandmark = fb;
                candidateName = fb.name;
                lastDecision = "Angle fallback";
            }
        }

        if (candidateLandmark == null)
        {
            ResetThresholdState();
            SetUi("-");
            LogMaybe(false, null, maxDistance, usedSphereRadius, usedBoxHalfExtents);
            return;
        }

        if (pendingLandmark != candidateLandmark)
        {
            pendingLandmark = candidateLandmark;
            pendingTime = 0f;
            currentTrackingLandmark = null;

            SetUi(candidateName ?? "-");
            LogMaybe(false, candidateName, maxDistance, usedSphereRadius, usedBoxHalfExtents);
            return;
        }

        pendingTime += Time.deltaTime;

        if (pendingTime < Mathf.Max(0f, gazeThresholdSeconds))
        {
            SetUi(candidateName ?? "-");
            LogMaybe(false, candidateName, maxDistance, usedSphereRadius, usedBoxHalfExtents);
            return;
        }

        currentTrackingLandmark = pendingLandmark;

        AddDuration(currentSceneName, currentTrackingLandmark.name, Time.deltaTime);
        float total = GetDuration(currentSceneName, currentTrackingLandmark.name);

        SetUi(currentTrackingLandmark.name);
        LogMaybe(true, currentTrackingLandmark.name, maxDistance, usedSphereRadius, usedBoxHalfExtents, total);
    }

    // ===== Screen window selection =====

    private Transform FindBestLandmarkInScreenWindow(HashSet<GameObject> allowed, float maxDistance)
    {
        if (mainCam == null) return null;

        if (cachedLandmarkRoots.Count == 0)
            RefreshLandmarkCache();

        float pX = Mathf.Clamp(screenWindowPercentX, 0.1f, 1f);
        float pY = Mathf.Clamp(screenWindowPercentY, 0.1f, 1f);

        float halfX = pX * 0.5f;
        float halfY = pY * 0.5f;

        float minX = 0.5f - halfX;
        float maxX = 0.5f + halfX;
        float minY = 0.5f - halfY;
        float maxY = 0.5f + halfY;

        Vector3 camPos = mainCam.transform.position;

        Transform best = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < cachedLandmarkRoots.Count; i++)
        {
            Transform lm = cachedLandmarkRoots[i];
            if (lm == null || !lm.gameObject.activeInHierarchy) continue;

            if (allowed != null && allowed.Count > 0 && !allowed.Contains(lm.gameObject))
                continue;

            Vector3 focus = GetLandmarkFocusPoint(lm);
            Vector3 vp = mainCam.WorldToViewportPoint(focus);

            if (vp.z <= 0f) continue;

            float dist = Vector3.Distance(camPos, focus);
            if (dist > maxDistance) continue;

            if (vp.x < minX || vp.x > maxX || vp.y < minY || vp.y > maxY)
                continue;

            if (screenWindowRequiresLineOfSight)
            {
                if (!HasLineOfSightToLandmark(lm, focus, maxDistance))
                    continue;
            }

            float dx = vp.x - 0.5f;
            float dy = vp.y - 0.5f;
            float score = dx * dx + dy * dy;

            if (score < bestScore)
            {
                bestScore = score;
                best = lm;
            }
        }

        if (best != null) lastDecision = $"ScreenWindow X={screenWindowPercentX:0.00} Y={screenWindowPercentY:0.00}";
        else lastDecision = $"No landmark in ScreenWindow X={screenWindowPercentX:0.00} Y={screenWindowPercentY:0.00}";

        return best;
    }

    private bool HasLineOfSightToLandmark(Transform landmarkRoot, Vector3 focus, float maxDistance)
    {
        Vector3 camPos = mainCam.transform.position;
        Vector3 dir = focus - camPos;
        float len = dir.magnitude;
        if (len < 1e-4f) return false;
        dir /= len;

        if (!Physics.Raycast(camPos, dir, out RaycastHit hit, Mathf.Min(len, maxDistance), gazeMask, triggerInteraction))
            return false;

        Transform hitTf = hit.collider != null ? hit.collider.transform : null;
        Transform hitRoot = allowLandmarkRootViaParents ? FindLandmarkRootByParents(hitTf) : hitTf;

        if (hitRoot == null || hitRoot != landmarkRoot)
            return false;

        lastHadHit = true;
        lastHitName = hitTf ? hitTf.name : "-";
        lastHitTag = hitTf ? hitTf.tag : "-";
        lastHitLayer = hitTf ? LayerMask.LayerToName(hitTf.gameObject.layer) : "-";
        lastHitIsTrigger = hit.collider != null && hit.collider.isTrigger;
        lastHitDistance = hit.distance;

        return true;
    }

    private Vector3 GetLandmarkFocusPoint(Transform lmRoot)
    {
        if (!screenWindowUseRendererBoundsCenter || lmRoot == null)
            return lmRoot != null ? lmRoot.position : Vector3.zero;

        Renderer r = lmRoot.GetComponentInChildren<Renderer>();
        if (r != null) return r.bounds.center;

        return lmRoot.position;
    }

    private void RefreshLandmarkCache()
    {
        cachedLandmarkRoots.Clear();

        GameObject[] tagged = GameObject.FindGameObjectsWithTag(landmarkTag);
        if (tagged == null || tagged.Length == 0) return;

        var seen = new HashSet<int>();
        for (int i = 0; i < tagged.Length; i++)
        {
            var go = tagged[i];
            if (go == null) continue;

            Transform t = go.transform;
            Transform root = allowLandmarkRootViaParents ? FindLandmarkRootByParents(t) : t;
            if (root == null) continue;

            int id = root.GetInstanceID();
            if (seen.Add(id))
                cachedLandmarkRoots.Add(root);
        }
    }

    // ===== Viewport gate for casts =====

    private bool IsCloseToDisableGate(Transform lmRoot, float hitDistance)
    {
        if (!disableViewportGateWhenClose) return false;
        if (disableViewportGateBelowDistance <= 0f) return false;

        float d = hitDistance;

        if (!closeCheckUsesHitDistance)
        {
            if (lmRoot != null && mainCam != null)
            {
                Vector3 focus = GetLandmarkFocusPoint(lmRoot);
                d = Vector3.Distance(mainCam.transform.position, focus);
            }
        }

        return (d > 0f && d <= disableViewportGateBelowDistance);
    }

    private bool PassesViewportGateForCasts(Transform lmRoot, float maxDistance, float hitDistance)
    {
        if (!requireViewportGateForCasts) return true;
        if (lmRoot == null || mainCam == null) return false;

        bool isClose = IsCloseToDisableGate(lmRoot, hitDistance);
        if (isClose && closeGateBypassMode == CloseGateBypassMode.SkipAll)
        {
            lastDecision = $"Viewport gate skipped ALL (close <= {disableViewportGateBelowDistance:0.00}m)";
            return true;
        }

        // Determine which parts of the gate to use for this call
        bool useCenterWindow = viewportGateUsesCenterWindow;
        bool useLineOfSight = viewportGateRequiresLineOfSight;

        if (isClose)
        {
            if (closeGateBypassMode == CloseGateBypassMode.SkipCenterWindowOnly) useCenterWindow = false;
            if (closeGateBypassMode == CloseGateBypassMode.SkipLineOfSightOnly) useLineOfSight = false;
        }

        Vector3 focus = GetLandmarkFocusPoint(lmRoot);
        Vector3 vp = mainCam.WorldToViewportPoint(focus);

        if (vp.z <= 0f) return false;

        // Always keep: must be on screen (prevents "riesig/off-screen" feeling)
        if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f)
            return false;

        if (useCenterWindow)
        {
            GetEffectiveWindowPercentsForCast(out float pX, out float pY);

            float halfX = pX * 0.5f;
            float halfY = pY * 0.5f;

            float minX = 0.5f - halfX;
            float maxX = 0.5f + halfX;
            float minY = 0.5f - halfY;
            float maxY = 0.5f + halfY;

            if (vp.x < minX || vp.x > maxX || vp.y < minY || vp.y > maxY)
                return false;
        }

        if (useLineOfSight)
        {
            if (!HasLineOfSightToLandmark(lmRoot, focus, maxDistance))
                return false;
        }

        if (isClose)
        {
            lastDecision = $"Viewport gate relaxed (mode={closeGateBypassMode}, close <= {disableViewportGateBelowDistance:0.00}m)";
        }

        return true;
    }

    // ===== Cast sizing based on "center % of screen" =====

    private void GetEffectiveWindowPercentsForCast(out float pX, out float pY)
    {
        pX = castWindowPercentOverrideX > 0f ? castWindowPercentOverrideX : screenWindowPercentX;
        pY = castWindowPercentOverrideY > 0f ? castWindowPercentOverrideY : screenWindowPercentY;

        pX = Mathf.Clamp(pX, 0.1f, 1f);
        pY = Mathf.Clamp(pY, 0.1f, 1f);
    }

    private float GetReferenceDistance(float maxDistance)
    {
        float dRef = castSizeUsesMaxDistance ? maxDistance : castReferenceDistance;
        return Mathf.Clamp(dRef, castMinRefDistance, castMaxRefDistance);
    }

    private void ComputeWindowHalfSizesAtDistance(float dRef, float windowPercentX, float windowPercentY, out float halfW, out float halfH)
    {
        float vHalfRad = Mathf.Deg2Rad * mainCam.fieldOfView * 0.5f;
        float fullHalfH = Mathf.Tan(vHalfRad) * dRef;
        float fullHalfW = fullHalfH * mainCam.aspect;

        halfH = fullHalfH * windowPercentY;
        halfW = fullHalfW * windowPercentX;
    }

    private float GetSphereRadiusForWindow(float maxDistance)
    {
        if (!useComputedCastSize)
            return Mathf.Clamp(sphereRadius, 0f, maxComputedSphereRadius);

        GetEffectiveWindowPercentsForCast(out float pX, out float pY);
        float dRef = GetReferenceDistance(maxDistance);

        ComputeWindowHalfSizesAtDistance(dRef, pX, pY, out float halfW, out float halfH);

        float r = sphereCoversCorners
            ? Mathf.Sqrt(halfW * halfW + halfH * halfH)
            : Mathf.Max(halfW, halfH);

        return Mathf.Clamp(r, minComputedSphereRadius, maxComputedSphereRadius);
    }

    private Vector3 GetBoxHalfExtentsForWindow(float maxDistance)
    {
        GetEffectiveWindowPercentsForCast(out float pX, out float pY);
        float dRef = GetReferenceDistance(maxDistance);

        ComputeWindowHalfSizesAtDistance(dRef, pX, pY, out float halfW, out float halfH);

        halfW = Mathf.Clamp(halfW, minBoxHalfExtents.x, maxBoxHalfExtents.x);
        halfH = Mathf.Clamp(halfH, minBoxHalfExtents.y, maxBoxHalfExtents.y);

        float halfD = Mathf.Max(0.001f, boxHalfDepth);
        return new Vector3(halfW, halfH, halfD);
    }

    // ===== SphereCast selection =====

    private Transform TryGetCandidateBySphereCast(HashSet<GameObject> allowed, float maxDistance, float castRadius, out string candidateName)
    {
        candidateName = null;

        Vector3 origin = mainCam.transform.position;
        Vector3 dir = mainCam.transform.forward;

        bool hit = Physics.SphereCast(origin, castRadius, dir, out RaycastHit hitInfo, maxDistance, gazeMask, triggerInteraction);
        if (!hit || hitInfo.collider == null)
        {
            lastDecision = "SphereCast no hit";
            return null;
        }

        FillHitDebug(hitInfo);

        Transform hitTf = hitInfo.collider.transform;
        Transform lmRoot = ExtractLandmarkRoot(hitTf);

        if (lmRoot == null)
        {
            lastDecision = "SphereCast hit is not a landmark";
            return null;
        }

        if (allowed != null && allowed.Count > 0 && !allowed.Contains(lmRoot.gameObject))
        {
            lastDecision = $"SphereCast hit landmark but NOT allowed ({lmRoot.name})";
            return null;
        }

        if (!PassesViewportGateForCasts(lmRoot, maxDistance, hitInfo.distance))
        {
            lastDecision = $"SphereCast hit {lmRoot.name} but viewport gate failed";
            return null;
        }

        candidateName = lmRoot.name;
        lastDecision = "SphereCast hit landmark";
        return lmRoot;
    }

    // ===== BoxCast selection =====

    private Transform TryGetCandidateByBoxCast(HashSet<GameObject> allowed, float maxDistance, Vector3 halfExtents, out string candidateName)
    {
        candidateName = null;

        Vector3 camPos = mainCam.transform.position;
        Vector3 dir = mainCam.transform.forward;

        Vector3 origin = camPos + dir * halfExtents.z;
        Quaternion orientation = mainCam.transform.rotation;

        bool hit = Physics.BoxCast(origin, halfExtents, dir, out RaycastHit hitInfo, orientation, maxDistance, gazeMask, triggerInteraction);
        if (!hit || hitInfo.collider == null)
        {
            lastDecision = "BoxCast no hit";
            return null;
        }

        FillHitDebug(hitInfo);

        Transform hitTf = hitInfo.collider.transform;
        Transform lmRoot = ExtractLandmarkRoot(hitTf);

        if (lmRoot == null)
        {
            lastDecision = "BoxCast hit is not a landmark";
            return null;
        }

        if (allowed != null && allowed.Count > 0 && !allowed.Contains(lmRoot.gameObject))
        {
            lastDecision = $"BoxCast hit landmark but NOT allowed ({lmRoot.name})";
            return null;
        }

        if (!PassesViewportGateForCasts(lmRoot, maxDistance, hitInfo.distance))
        {
            lastDecision = $"BoxCast hit {lmRoot.name} but viewport gate failed";
            return null;
        }

        candidateName = lmRoot.name;
        lastDecision = "BoxCast hit landmark";
        return lmRoot;
    }

    private Transform ExtractLandmarkRoot(Transform hitTf)
    {
        if (!trackOnlyIfHitIsLandmark)
            return hitTf;

        if (hitTf == null) return null;

        return allowLandmarkRootViaParents
            ? FindLandmarkRootByParents(hitTf)
            : (hitTf.CompareTag(landmarkTag) ? hitTf : null);
    }

    private void FillHitDebug(RaycastHit hitInfo)
    {
        lastHadHit = true;
        Transform tf = hitInfo.collider.transform;
        lastHitName = tf ? tf.name : "-";
        lastHitTag = tf ? tf.tag : "-";
        lastHitLayer = tf ? LayerMask.LayerToName(tf.gameObject.layer) : "-";
        lastHitIsTrigger = hitInfo.collider.isTrigger;
        lastHitDistance = hitInfo.distance;
    }

    // ===== Angle fallback =====

    private Transform FindBestLandmarkByAngle(HashSet<GameObject> allowed, float maxDistance)
    {
        GameObject[] candidates = GameObject.FindGameObjectsWithTag(landmarkTag);
        if (candidates == null || candidates.Length == 0) return null;

        Vector3 camPos = mainCam.transform.position;
        Vector3 camFwd = mainCam.transform.forward;

        float bestAngle = float.MaxValue;
        Transform best = null;

        float maxAng = Mathf.Max(0.1f, fallbackMaxAngleDeg);
        float maxDist = fallbackUsesMaxDistance ? maxDistance : float.MaxValue;

        for (int i = 0; i < candidates.Length; i++)
        {
            var go = candidates[i];
            if (go == null || !go.activeInHierarchy) continue;

            Transform root = allowLandmarkRootViaParents ? FindLandmarkRootByParents(go.transform) : go.transform;
            if (root == null) continue;

            if (fallbackRespectsZones && allowed != null && allowed.Count > 0 && !allowed.Contains(root.gameObject))
                continue;

            Vector3 to = root.position - camPos;
            float dist = to.magnitude;
            if (dist > maxDist) continue;
            if (dist < 1e-4f) continue;

            float angle = Vector3.Angle(camFwd, to);
            if (angle <= maxAng && angle < bestAngle)
            {
                bestAngle = angle;
                best = root;
            }
        }

        return best;
    }

    private void ResolveCamera()
    {
        if (mainCam != null) return;

        var cam = Camera.main;
        if (cam != null)
        {
            mainCam = cam;
            return;
        }

        var go = GameObject.Find(fallbackCameraObjectName);
        if (go != null)
        {
            var c = go.GetComponentInChildren<Camera>();
            if (c != null) mainCam = c;
        }
    }

    private void LogMaybe(bool tracking, string landmarkName, float maxDistance, float usedSphereRadius, Vector3 usedBoxHalfExtents, float total = 0f)
    {
        if (!debugEnabled) return;
        if (frame % Mathf.Max(1, debugEveryNFrames) != 0) return;

        string mode = selectionMode.ToString();
        string castInfo = mode == "SphereCast"
            ? $"sphereR={usedSphereRadius:0.000}"
            : (mode == "BoxCast" ? $"boxHalf=({usedBoxHalfExtents.x:0.000},{usedBoxHalfExtents.y:0.000},{usedBoxHalfExtents.z:0.000})" : "screenWindow");

        if (tracking)
        {
            Debug.Log(
                $"[LandmarkGazeZoneTracker][TRACK] mode={mode} scene={currentSceneName} landmark={landmarkName} total={total:0.00}s | " +
                $"hit={(lastHadHit ? lastHitName : "-")} tag={lastHitTag} layer={lastHitLayer} trigger={lastHitIsTrigger} dist={lastHitDistance:0.00} | " +
                $"zones={activeZones.Count} maxDist={maxDistance:0.00} {castInfo} pendingTime={pendingTime:0.00}/{gazeThresholdSeconds:0.00} | why={lastDecision}"
            );
        }
        else
        {
            Debug.Log(
                $"[LandmarkGazeZoneTracker][PENDING/NO-TRACK] mode={mode} scene={currentSceneName} lm={landmarkName ?? "-"} | " +
                $"hit={(lastHadHit ? lastHitName : "-")} tag={lastHitTag} layer={lastHitLayer} trigger={lastHitIsTrigger} dist={lastHitDistance:0.00} | " +
                $"zones={activeZones.Count} maxDist={maxDistance:0.00} {castInfo} pendingTime={pendingTime:0.00}/{gazeThresholdSeconds:0.00} | why={lastDecision}"
            );
        }
    }

    private void ResetThresholdState()
    {
        pendingLandmark = null;
        pendingTime = 0f;
        currentTrackingLandmark = null;
    }

    private void ResetHitDebug()
    {
        lastHadHit = false;
        lastHitName = "-";
        lastHitTag = "-";
        lastHitLayer = "-";
        lastHitIsTrigger = false;
        lastHitDistance = -1f;
    }

    private Transform FindLandmarkRootByParents(Transform t)
    {
        Transform cur = t;
        Transform lastTagged = null;
        while (cur != null)
        {
            if (cur.CompareTag(landmarkTag)) lastTagged = cur;
            cur = cur.parent;
        }
        return lastTagged;
    }

    private HashSet<GameObject> CollectAllowedLandmarks()
    {
        if (activeZones.Count == 0) return null;

        var set = new HashSet<GameObject>();
        foreach (var z in activeZones)
        {
            if (z == null) continue;
            z.FillAllowed(set);
        }
        return set;
    }

    private void AddDuration(string sceneName, string landmarkName, float delta)
    {
        if (string.IsNullOrEmpty(sceneName) || string.IsNullOrEmpty(landmarkName)) return;

        if (!durationsByScene.TryGetValue(sceneName, out var perLm))
        {
            perLm = new Dictionary<string, float>();
            durationsByScene[sceneName] = perLm;
        }

        if (!perLm.ContainsKey(landmarkName)) perLm[landmarkName] = 0f;
        perLm[landmarkName] += delta;
    }

    private float GetDuration(string sceneName, string landmarkName)
    {
        if (durationsByScene.TryGetValue(sceneName, out var perLm) &&
            perLm.TryGetValue(landmarkName, out var v))
            return v;
        return 0f;
    }

    private void SetUi(string landmarkNameOrDash)
    {
        if (!showUiDebug) return;

        string s = uiOnlyLandmarkName ? landmarkNameOrDash : landmarkNameOrDash;

        if (uiText != null) uiText.text = s;
        if (uiTmpText != null) uiTmpText.text = s;
    }

    private void SaveCsv(string reason, StudySession session)
    {
        if (session == null) return;

        string participant = session.ParticipantName;
        string fileName = string.IsNullOrWhiteSpace(csvFileNameOverride)
            ? $"{SanitizeForFilename(participant)}_gaze.csv"
            : csvFileNameOverride;

        string path = (StudySession.Instance != null)
            ? StudySession.Instance.GetParticipantFilePath(fileName)
            : Path.Combine(Application.persistentDataPath, fileName);

        var sb = new StringBuilder(64 * 1024);

        // Keep existing columns, append new ones at the end
        sb.AppendLine("participant,sessionStartUtc,sessionStopUtc,saveReason,scene,landmark,durationSeconds,sessionStartUnixMs,sessionStopUnixMs");

        string startIso = session.SessionStartUtc.ToString("o", CultureInfo.InvariantCulture);
        string stopIso = session.SessionStopUtc.ToString("o", CultureInfo.InvariantCulture);

        long startUnixMs = StudySession.ToUnixMs(session.SessionStartUtc);
        long stopUnixMs = StudySession.ToUnixMs(session.SessionStopUtc);

        foreach (var sceneKvp in durationsByScene)
        {
            string sc = sceneKvp.Key;
            foreach (var lmKvp in sceneKvp.Value)
            {
                sb.Append(EscapeCsv(participant)).Append(",");
                sb.Append(EscapeCsv(startIso)).Append(",");
                sb.Append(EscapeCsv(stopIso)).Append(",");
                sb.Append(EscapeCsv(reason)).Append(",");
                sb.Append(EscapeCsv(sc)).Append(",");
                sb.Append(EscapeCsv(lmKvp.Key)).Append(",");
                sb.Append(lmKvp.Value.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");
                sb.Append(startUnixMs.ToString(CultureInfo.InvariantCulture)).Append(",");
                sb.Append(stopUnixMs.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine();
            }
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        if (debugEnabled) Debug.Log($"[LandmarkGazeZoneTracker][SAVED] {path}");
    }


    private static string EscapeCsv(string s)
    {
        if (s == null) return "";
        bool mustQuote = s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r");
        if (!mustQuote) return s;
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }

    private static string SanitizeForFilename(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "unknown";
        foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
        return value.Trim();
    }

    // ===== ZONE CALLBACKS =====

    public void NotifyZoneEnter(LandmarkGazeZone zone)
    {
        if (zone == null) return;
        activeZones.Add(zone);

        if (debugEnabled)
            Debug.Log($"[LandmarkGazeZoneTracker][ZONE-ENTER] zone={zone.name} activeZones={activeZones.Count}");
    }

    public void NotifyZoneExit(LandmarkGazeZone zone)
    {
        if (zone == null) return;
        activeZones.Remove(zone);

        if (debugEnabled)
            Debug.Log($"[LandmarkGazeZoneTracker][ZONE-EXIT] zone={zone.name} activeZones={activeZones.Count}");
    }
}

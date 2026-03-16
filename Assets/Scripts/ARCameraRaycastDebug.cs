using UnityEngine;

/// <summary>
/// Hänge dieses Script an IRGENDEIN GameObject (z.B. ein leeres "Debug").
/// Es findet alle aktiven Cameras, zeigt welche wirklich rendert,
/// loggt deren Transform (Euler + Quaternion), forward/up/right,
/// und macht Raycasts aus der Bildschirmmitte (Viewport 0.5/0.5) + optional Maus/Touch.
/// Zusätzlich zeichnet es Debug-Rays in der Scene View.
/// </summary>
public class ARCameraRaycastDebug : MonoBehaviour
{
    [Header("Camera Source")]
    [Tooltip("Wenn gesetzt: genau diese Kamera wird benutzt.")]
    public Camera overrideCamera;

    [Tooltip("Wenn true: nimmt Camera.main (MainCamera-Tag).")]
    public bool useMainCamera = true;

    [Tooltip("Wenn false: nimmt die aktuell 'beste' aktive Kamera (siehe Heuristik).")]
    public bool autoPickIfNoOverride = true;

    [Header("Raycast")]
    public float maxDistance = 50f;
    public LayerMask mask = ~0;
    public QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

    [Header("Output")]
    [Tooltip("Log jede N Frames (reduziert Spam).")]
    public int logEveryNFrames = 10;

    [Tooltip("Debug.DrawRay Länge.")]
    public float drawLength = 5f;

    [Tooltip("Zusätzlich Raycast von Mausposition (Editor) / Touch (Android).")]
    public bool alsoRayFromPointer = true;

    [Header("Extra Checks")]
    [Tooltip("Vergleicht Update vs LateUpdate um Timing-Probleme zu erkennen.")]
    public bool compareUpdateAndLateUpdate = true;

    private Camera picked;
    private int frame;

    // Snapshot Update
    private Vector3 updEuler, updForward;
    private Quaternion updQuat;

    void Awake()
    {
        // Keine Arbeit hier nötig, aber Awake hilft, falls du Dinge sehr früh sehen willst.
    }

    void Start()
    {
        PickCamera();
        LogAllCamerasOnce();
    }

    void Update()
    {
        frame++;

        PickCameraIfNeeded();

        if (picked == null)
        {
            if (frame % logEveryNFrames == 0)
                Debug.LogWarning("[ARCameraRaycastDebug] No camera picked/found.");
            return;
        }

        // Snapshot in Update
        updEuler = picked.transform.eulerAngles;
        updQuat = picked.transform.rotation;
        updForward = picked.transform.forward;

        DoRaycasts("UPDATE", picked);

        if (frame % logEveryNFrames == 0)
        {
            LogCameraState("UPDATE", picked);
        }
    }

    void LateUpdate()
    {
        if (!compareUpdateAndLateUpdate) return;
        if (picked == null) return;

        DoRaycasts("LATE", picked);

        if (frame % logEveryNFrames == 0)
        {
            // Timing-Diff
            Vector3 lateEuler = picked.transform.eulerAngles;
            Quaternion lateQuat = picked.transform.rotation;
            Vector3 lateForward = picked.transform.forward;

            float eulerDiff = Vector3.Distance(updEuler, lateEuler);
            float forwardDiff = Vector3.Angle(updForward, lateForward);
            float quatDot = Mathf.Abs(Quaternion.Dot(updQuat, lateQuat)); // 1 = identisch

            Debug.Log(
                $"[ARCameraRaycastDebug][TIMING] " +
                $"EulerDiff(Update->Late)={eulerDiff:0.000} | " +
                $"ForwardAngleDiff={forwardDiff:0.000}deg | " +
                $"QuatDot={quatDot:0.00000}"
            );
        }
    }

    private void PickCameraIfNeeded()
    {
        if (overrideCamera != null)
        {
            picked = overrideCamera;
            return;
        }

        if (!autoPickIfNoOverride && useMainCamera)
        {
            picked = Camera.main;
            return;
        }

        // Auto-pick regelmäßig neu, falls Vuforia/Unity Cameras toggled
        // (nur alle paar Frames, damit es nicht nervt)
        if (frame % 30 == 0 || picked == null || !picked.isActiveAndEnabled)
        {
            PickCamera();
        }
    }

    private void PickCamera()
    {
        if (overrideCamera != null)
        {
            picked = overrideCamera;
            return;
        }

        if (useMainCamera && Camera.main != null)
        {
            picked = Camera.main;
            return;
        }

        if (!autoPickIfNoOverride)
        {
            picked = Camera.main;
            return;
        }

        // Heuristik: nimm aktive Kamera mit höchstem depth, enabled, und die tatsächlich rendert
        Camera best = null;
        float bestScore = float.NegativeInfinity;

        var cams = Camera.allCameras;
        for (int i = 0; i < cams.Length; i++)
        {
            var c = cams[i];
            if (c == null) continue;

            float score = 0f;

            if (c.isActiveAndEnabled) score += 10f;
            if (c.gameObject.activeInHierarchy) score += 5f;
            if (c.targetTexture == null) score += 2f; // typische Main-Render cam
            score += c.depth; // höhere depth -> eher "oben"
            if (c.tag == "MainCamera") score += 3f;

            // Wenn Kamera nichts rendert (cullingMask 0), dann eher nicht
            if (c.cullingMask == 0) score -= 100f;

            if (score > bestScore)
            {
                bestScore = score;
                best = c;
            }
        }

        picked = best;
    }

    private void DoRaycasts(string phase, Camera cam)
    {
        // Ray aus Bildschirmmitte (Viewport) - das ist der wichtigste
        Ray centerRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Debug.DrawRay(centerRay.origin, centerRay.direction * drawLength);

        bool hitCenter = Physics.Raycast(centerRay, out RaycastHit centerHit, maxDistance, mask, triggerInteraction);

        // Optional: Pointer-Ray
        bool hitPointer = false;
        Ray pointerRay = default;
        RaycastHit pointerHit = default;

        if (alsoRayFromPointer)
        {
            if (TryGetPointerRay(cam, out pointerRay))
            {
                Debug.DrawRay(pointerRay.origin, pointerRay.direction * drawLength);
                hitPointer = Physics.Raycast(pointerRay, out pointerHit, maxDistance, mask, triggerInteraction);
            }
        }

        if (frame % logEveryNFrames != 0) return;

        // Zentrum Log
        Debug.Log(
            $"[ARCameraRaycastDebug][{phase}] " +
            $"Cam={cam.name} tag={cam.tag} enabled={cam.enabled} active={cam.gameObject.activeInHierarchy} depth={cam.depth:0.00}\n" +
            $"   CamEuler={FmtV3(cam.transform.eulerAngles)} | CamQuat={FmtQ(cam.transform.rotation)}\n" +
            $"   forward={FmtV3(cam.transform.forward)} (y={cam.transform.forward.y:0.000})\n" +
            $"   CENTER Ray dir={FmtV3(centerRay.direction)} (y={centerRay.direction.y:0.000}) => " +
            (hitCenter ? $"HIT {HitStr(centerHit)}" : "NO HIT")
        );

        // Pointer Log
        if (alsoRayFromPointer && pointerRay.direction != Vector3.zero)
        {
            Debug.Log(
                $"[ARCameraRaycastDebug][{phase}] POINTER Ray dir={FmtV3(pointerRay.direction)} (y={pointerRay.direction.y:0.000}) => " +
                (hitPointer ? $"HIT {HitStr(pointerHit)}" : "NO HIT")
            );
        }
    }

    private void LogCameraState(string phase, Camera cam)
    {
        Debug.Log(
            $"[ARCameraRaycastDebug][{phase}][STATE] " +
            $"pos={FmtV3(cam.transform.position)} | euler={FmtV3(cam.transform.eulerAngles)} | quat={FmtQ(cam.transform.rotation)}\n" +
            $"   forward={FmtV3(cam.transform.forward)} up={FmtV3(cam.transform.up)} right={FmtV3(cam.transform.right)}"
        );
    }

    private void LogAllCamerasOnce()
    {
        var cams = Camera.allCameras;
        Debug.Log($"[ARCameraRaycastDebug] Found {cams.Length} cameras (Camera.allCameras).");

        for (int i = 0; i < cams.Length; i++)
        {
            var c = cams[i];
            if (c == null) continue;

            Debug.Log(
                $"[ARCameraRaycastDebug] Cam#{i}: {c.name} tag={c.tag} enabled={c.enabled} active={c.gameObject.activeInHierarchy} " +
                $"depth={c.depth:0.00} cullingMask=0x{c.cullingMask:X} " +
                $"pos={FmtV3(c.transform.position)} euler={FmtV3(c.transform.eulerAngles)}"
            );
        }

        Debug.Log($"[ARCameraRaycastDebug] Picked camera: {(picked != null ? picked.name : "NULL")}");
    }

    private bool TryGetPointerRay(Camera cam, out Ray ray)
    {
        ray = default;

#if UNITY_EDITOR || UNITY_STANDALONE
        // Maus im Editor/Standalone
        if (Input.mousePresent)
        {
            ray = cam.ScreenPointToRay(Input.mousePosition);
            return true;
        }
#endif

        // Touch auf Mobile
        if (Input.touchCount > 0)
        {
            var t = Input.GetTouch(0);
            ray = cam.ScreenPointToRay(t.position);
            return true;
        }

        return false;
    }

    private static string HitStr(RaycastHit hit)
    {
        // Collider + (optional) Root + Distance
        string root = hit.transform.root != null ? hit.transform.root.name : "-";
        return $"{hit.collider.name} (tf={hit.transform.name}, root={root}, dist={hit.distance:0.00}) point={FmtV3(hit.point)}";
    }

    private static string FmtV3(Vector3 v) => $"({v.x:0.000}, {v.y:0.000}, {v.z:0.000})";
    private static string FmtQ(Quaternion q) => $"({q.x:0.00000}, {q.y:0.00000}, {q.z:0.00000}, {q.w:0.00000})";
}

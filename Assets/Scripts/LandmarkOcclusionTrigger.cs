using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Poor man's occlusion:
/// Attach to a GameObject with a BoxCollider set to "Is Trigger".
/// Automatically uses the collider on the MainCamera (tagged "MainCamera") as probe.
/// When the camera collider is inside this trigger, assigned landmarks are disabled; on exit re-enabled.
///
/// Requirements:
/// - This object has a BoxCollider with IsTrigger = true.
/// - The ARCamera (tag MainCamera) must have a Collider (recommended on a child "sphere").
///   If the collider is on a child, this script will find it.
/// - At least one of the two colliders must have a Rigidbody (your camera sphere already has one).
/// </summary>
public class LandmarkOcclusionTrigger : MonoBehaviour
{
    [Header("Landmarks to toggle")]
    public List<GameObject> landmarks = new List<GameObject>();

    [Header("Behavior")]
    public bool disableWholeObject = true;

    [Header("Auto-find probe")]
    [Tooltip("If true, searches for a collider on the MainCamera's children too.")]
    public bool searchChildren = true;

    private Collider probeCollider;
    private int insideCount = 0;

    private void Reset()
    {
        var bc = GetComponent<BoxCollider>();
        if (bc != null) bc.isTrigger = true;
    }

    private void Awake()
    {
        EnsureTrigger();

        // Find ARCamera by tag "MainCamera"
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = GameObject.FindGameObjectWithTag("MainCamera");
            if (camGo != null) cam = camGo.GetComponent<Camera>();
        }

        if (cam == null)
        {
            Debug.LogError("[LandmarkOcclusionTrigger] No MainCamera found. Ensure ARCamera has tag MainCamera.");
            enabled = false;
            return;
        }

        // Find collider on camera or its children (sphere)
        probeCollider = cam.GetComponent<Collider>();
        if (probeCollider == null && searchChildren)
            probeCollider = cam.GetComponentInChildren<Collider>(true);

        if (probeCollider == null)
        {
            Debug.LogError("[LandmarkOcclusionTrigger] MainCamera found but no Collider on it or children. Add a Sphere collider child to ARCamera.");
            enabled = false;
            return;
        }
    }

    private void EnsureTrigger()
    {
        var bc = GetComponent<Collider>();
        if (bc == null)
        {
            Debug.LogError("[LandmarkOcclusionTrigger] No Collider on this object. Add a BoxCollider.");
            enabled = false;
            return;
        }

        if (!bc.isTrigger)
        {
            Debug.LogWarning("[LandmarkOcclusionTrigger] Collider was not trigger. Setting isTrigger=true.");
            bc.isTrigger = true;
        }
    }

    private bool IsProbe(Collider other)
    {
        if (probeCollider == null) return false;
        return other == probeCollider;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsProbe(other)) return;

        insideCount++;
        if (insideCount == 1)
            SetLandmarksActive(false);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsProbe(other)) return;

        insideCount = Mathf.Max(insideCount - 1, 0);
        if (insideCount == 0)
            SetLandmarksActive(true);
    }

    private void SetLandmarksActive(bool active)
    {
        for (int i = 0; i < landmarks.Count; i++)
        {
            var go = landmarks[i];
            if (go == null) continue;

            if (disableWholeObject)
            {
                go.SetActive(active);
            }
            else
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.enabled = active;

                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    c.enabled = active;
            }
        }
    }
}

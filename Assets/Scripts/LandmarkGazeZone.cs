using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class LandmarkGazeZone : MonoBehaviour
{
    [Header("Allowed Landmarks (drag root OR child, wird auf Root normalisiert)")]
    public List<GameObject> allowedLandmarks = new List<GameObject>();

    [Header("Landmark Tag")]
    public string landmarkTag = "Landmark";

    private void Reset()
    {
        var c = GetComponent<Collider>();
        if (c != null) c.isTrigger = true;
    }

    public void FillAllowed(HashSet<GameObject> set)
    {
        if (set == null) return;

        for (int i = 0; i < allowedLandmarks.Count; i++)
        {
            var go = allowedLandmarks[i];
            if (go == null) continue;

            // Normalisierung: wenn Child referenziert, nimm das Landmark-Root (Tag Landmark)
            var root = FindLandmarkRootByParents(go.transform);
            if (root != null)
                set.Add(root.gameObject);
            else
                set.Add(go);
        }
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

    private void OnTriggerEnter(Collider other)
    {
        var tracker = FindObjectOfType<LandmarkGazeZoneTracker>();
        if (tracker != null) tracker.NotifyZoneEnter(this);
    }

    private void OnTriggerExit(Collider other)
    {
        var tracker = FindObjectOfType<LandmarkGazeZoneTracker>();
        if (tracker != null) tracker.NotifyZoneExit(this);
    }
}

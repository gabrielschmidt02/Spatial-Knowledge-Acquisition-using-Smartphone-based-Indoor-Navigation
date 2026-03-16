using UnityEngine;
using System.Collections.Generic;

public class ArrowsAlongLineRenderer : MonoBehaviour
{
    public LineRenderer target1LineRenderer; // LineRenderer for Target 1
    public LineRenderer target2LineRenderer; // LineRenderer for Target 2

    public GameObject arrowPrefab;    // The arrow prefab to instantiate
    public float arrowSpacing = 1.0f; // Spacing between arrows along the line

    public TrackingStatus[] target1Tracking; // Tracking components for Target 1
    public TrackingStatus[] target2Tracking; // Tracking components for Target 2

    private List<GameObject> target1ArrowInstances = new List<GameObject>();
    private List<GameObject> target2ArrowInstances = new List<GameObject>();

    public float arrowHeight;

    void Update()
    {
        // Disable the LineRenderer visuals
        HideLineRenderer(target1LineRenderer);
        HideLineRenderer(target2LineRenderer);

        // Determine which group is being tracked
        bool isTarget1Tracked = IsAnyTracked(target1Tracking);
        bool isTarget2Tracked = IsAnyTracked(target2Tracking);

        if (isTarget1Tracked)
        {
            // Enable Target 1 arrows and disable Target 2 arrows
            UpdateArrows(target1LineRenderer, target1ArrowInstances);
            DisableArrows(target2ArrowInstances);
        }
        else if (isTarget2Tracked)
        {
            // Enable Target 2 arrows and disable Target 1 arrows
            UpdateArrows(target2LineRenderer, target2ArrowInstances);
            DisableArrows(target1ArrowInstances);
        }
        else
        {
            // Disable all arrows if no target is being tracked
            DisableArrows(target1ArrowInstances);
            DisableArrows(target2ArrowInstances);
        }
    }

    private void HideLineRenderer(LineRenderer lineRenderer)
    {
        if (lineRenderer != null)
        {
            lineRenderer.startColor = new Color(0, 0, 0, 0); // Transparent
            lineRenderer.endColor = new Color(0, 0, 0, 0);   // Transparent
        }
    }

    private bool IsAnyTracked(TrackingStatus[] trackingArray)
    {
        foreach (var tracking in trackingArray)
        {
            if (tracking.isTracking)
                return true;
        }
        return false;
    }

    private void UpdateArrows(LineRenderer lineRenderer, List<GameObject> arrowInstances)
    {
        if (lineRenderer.positionCount < 2)
            return;

        // Calculate the total length of the LineRenderer
        float totalLength = 0f;
        for (int i = 0; i < lineRenderer.positionCount - 1; i++)
        {
            totalLength += Vector3.Distance(lineRenderer.GetPosition(i), lineRenderer.GetPosition(i + 1));
        }

        // Calculate the required number of arrows
        int requiredArrows = Mathf.FloorToInt(totalLength / arrowSpacing);

        // Add more arrows if needed
        while (arrowInstances.Count < requiredArrows)
        {
            GameObject newArrow = Instantiate(arrowPrefab, Vector3.zero, Quaternion.identity);
            arrowInstances.Add(newArrow);
        }

        // Remove extra arrows if the line becomes shorter
        while (arrowInstances.Count > requiredArrows)
        {
            Destroy(arrowInstances[arrowInstances.Count - 1]);
            arrowInstances.RemoveAt(arrowInstances.Count - 1);
        }

        // Position and rotate the arrows along the LineRenderer
        float accumulatedDistance = 0f;
        int arrowIndex = 0;

        for (int i = 0; i < lineRenderer.positionCount - 1 && arrowIndex < arrowInstances.Count; i++)
        {
            Vector3 startPoint = lineRenderer.GetPosition(i);
            Vector3 endPoint = lineRenderer.GetPosition(i + 1);

            float segmentLength = Vector3.Distance(startPoint, endPoint);

            while (accumulatedDistance + arrowSpacing <= segmentLength && arrowIndex < arrowInstances.Count)
            {
                accumulatedDistance += arrowSpacing;
                float t = accumulatedDistance / segmentLength;
                Vector3 arrowPosition = Vector3.Lerp(startPoint, endPoint, t);

                // Position and rotate the arrow
                arrowInstances[arrowIndex].transform.position = arrowPosition + new Vector3(0, arrowHeight, 0);
                arrowInstances[arrowIndex].transform.rotation = Quaternion.LookRotation(endPoint - startPoint);
                arrowInstances[arrowIndex].transform.Rotate(0, 90, 0);
                arrowIndex++;
            }

            accumulatedDistance -= segmentLength;
        }
    }

    private void DisableArrows(List<GameObject> arrowInstances)
    {
        foreach (var arrow in arrowInstances)
        {
            arrow.SetActive(false);
        }
    }
}
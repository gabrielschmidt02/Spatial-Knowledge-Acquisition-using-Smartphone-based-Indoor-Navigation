using UnityEngine;
using System.Collections.Generic;

public class DynamicArrowsAlongLineRenderer : MonoBehaviour
{
    public LineRenderer lineRenderer; // The LineRenderer component
    public GameObject arrowPrefab;    // The arrow prefab to instantiate
    public float arrowSpacing = 1.0f; // Spacing between arrows along the line
    public TrackingStatus[] tracking;
    private List<GameObject> arrowInstances = new List<GameObject>();
    public float arrowHeight;
    public bool isLineEnabled;
    void Update()
    {
        lineRenderer.startColor = new Color(0, 0, 0, 0);
        lineRenderer.endColor = new Color(0, 0, 0, 0);
        for (int k = 0; k <= tracking.Length; k++)
        {
            if (tracking[k].isTracking)
            {
                isLineEnabled = true;
                if (lineRenderer.positionCount < 2)
                {
                    //Debug.LogWarning("LineRenderer does not have enough points.");
                    return;
                }

                // Calculate the total length of the LineRenderer
                float totalLength = 0f;
                for (int i = 0; i < lineRenderer.positionCount - 1; i++)
                {
                    totalLength += Vector3.Distance(lineRenderer.GetPosition(i), lineRenderer.GetPosition(i + 1));
                }

                // Calculate the required number of arrows based on the total length and spacing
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

                for(int i=1; i < arrowInstances.Count; i++)
                {
                    arrowInstances[i].SetActive(false);
                }


            }


        }

        //if (lineRenderer.enabled == false)
        //{
        //    isLineEnabled = false;
        //    foreach(GameObject obj in GameObject.FindGameObjectsWithTag("Arrow"))
        //    {
        //        Destroy(obj.gameObject);
        //    }
            
        //}


    }
}
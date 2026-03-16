using UnityEngine;

public class ArrowFollowLine : MonoBehaviour
{
    public LineRenderer lineRenderer; // The LineRenderer component
    public GameObject arrowPrefab;    // The arrow prefab to instantiate
    public Transform userTransform;   // The transform of the user or player
    public float arrowHeight = 1.0f;  // Height of the arrow above the line

    private GameObject arrowInstance; // The single arrow instance
    private int currentSegmentIndex = 0; // Tracks which segment the arrow is pointing to

    void Start()
    {
        if (arrowPrefab != null)
        {
            // Instantiate the arrow and store a reference
            arrowInstance = Instantiate(arrowPrefab, Vector3.zero, Quaternion.identity);
        }
    }

    void Update()
    {
        if (lineRenderer.positionCount < 2)
        {
            Debug.LogWarning("LineRenderer does not have enough points.");
            return;
        }

        // Ensure the current segment index is within bounds
        if (currentSegmentIndex >= lineRenderer.positionCount - 1)
        {
            Debug.Log("Reached the destination.");
            if (arrowInstance != null)
            {
                arrowInstance.SetActive(false); // Hide the arrow when the destination is reached
            }
            return;
        }

        // Get the start and end points of the current segment
        Vector3 startPoint = lineRenderer.GetPosition(currentSegmentIndex);
        Vector3 endPoint = lineRenderer.GetPosition(currentSegmentIndex + 1);

        // Determine the position of the user relative to the current segment
        Vector3 userPosition = userTransform.position;
        float segmentLength = Vector3.Distance(startPoint, endPoint);
        float distanceToSegment = Vector3.Distance(userPosition, endPoint);

        // Check if the user has reached the end of the current segment
        if (distanceToSegment < 0.1f) // Threshold for reaching a segment end
        {
            currentSegmentIndex++;
            return;
        }

        // Position and orient the arrow on the current segment
        if (arrowInstance != null)
        {
            Vector3 arrowPosition = Vector3.Lerp(startPoint, endPoint, 0.5f); // Place arrow halfway
            arrowPosition.y += arrowHeight; // Adjust height
            arrowInstance.transform.position = arrowPosition;

            // Rotate the arrow to point towards the next position
            Vector3 direction = (endPoint - startPoint).normalized;
            arrowInstance.transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}
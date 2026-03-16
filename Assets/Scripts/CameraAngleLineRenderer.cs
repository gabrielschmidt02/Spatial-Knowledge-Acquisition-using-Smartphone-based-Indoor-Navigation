using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class CameraAngleLineRenderer : MonoBehaviour
{
    public LineRenderer lineRenderer;
    public Camera ARCamera;
    public TextMeshProUGUI UIText;
    public GameObject PanelCameraAngle;
    public GameObject instructionPanel;
    private void Update()
    {
        // Calculate the vector representing the line renderer's direction
        Vector3 lineRendererDirection = lineRenderer.GetPosition(1) - lineRenderer.GetPosition(0);

        // Calculate the angle between the camera's forward direction and the line renderer's direction
        float angle = Vector3.Angle(ARCamera.transform.forward, lineRendererDirection);

        // Check if the angle is greater than a threshold (e.g., 30 degrees)
        if (angle > 50f && !instructionPanel.activeSelf)
        {
            PanelCameraAngle.gameObject.SetActive(true);
            UIText.text = "Please turn around to see the directions";
            // User needs to turn to see the line renderer
            Debug.Log("Turn " + angle + " degrees to see the line renderer.");
        }
        else if (instructionPanel.activeSelf)
        {
            PanelCameraAngle.gameObject.SetActive(false);
            UIText.text = " ";
        }
        else
        {
            PanelCameraAngle.gameObject.SetActive(false);
            UIText.text = " ";
       
           
        }

       
    }
}

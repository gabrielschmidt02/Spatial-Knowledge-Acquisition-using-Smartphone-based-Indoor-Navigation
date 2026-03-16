using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LookAtCamera : MonoBehaviour
{
    private Transform cam;

    void Start()
    {
        cam = Camera.main?.transform;

        if (cam == null)
            Debug.LogWarning("Camera.main ist NULL – hat deine ARCamera den Tag 'MainCamera'?");
    }

    void Update()
    {
        if (cam == null) return;

        // Debug-Ausgabe der Kamera-Position
        //Debug.Log("Camera Position: " + cam.position.ToString("F3"));

        Vector3 ziel = new Vector3(cam.position.x, transform.position.y, cam.position.z);
        transform.LookAt(ziel);
    }
}

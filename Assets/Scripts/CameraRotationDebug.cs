using UnityEngine;

public class CameraRotationDebug : MonoBehaviour
{
    Camera cam;

    void Awake()
    {
        cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
    }

    void Update()
    {
        if (cam == null) return;

        // 1) Direkt Euler (kann täuschen)
        Vector3 selfEuler = transform.eulerAngles;
        Vector3 camEuler = cam.transform.eulerAngles;

        // 2) Quaternion (die echte Rotation)
        Quaternion camRot = cam.transform.rotation;

        // 3) Stabilere Winkel aus Vektoren
        // Pitch: Neigung hoch/runter relativ zur Horizontalen
        Vector3 f = cam.transform.forward.normalized;
        float pitch = Mathf.Atan2(f.y, new Vector2(f.x, f.z).magnitude) * Mathf.Rad2Deg;

        // Roll: "Kippen" um Forward-Achse (aus Up-Vektor)
        Vector3 up = cam.transform.up.normalized;
        // Roll relativ zur Welt-Up:
        float roll = Vector3.SignedAngle(Vector3.up, up, cam.transform.forward);

        Debug.Log(
            $"[Self euler] {selfEuler} | [Cam euler] {camEuler} | [Cam quat] {camRot} | pitch={pitch:F1} roll={roll:F1}"
        );
    }
}

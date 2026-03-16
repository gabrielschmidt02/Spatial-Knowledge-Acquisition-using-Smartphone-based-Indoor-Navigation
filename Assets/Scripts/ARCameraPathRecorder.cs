using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ARCameraPathRecorder : MonoBehaviour, IStudySessionModule
{
    [Header("Sampling")]
    public float samplingRate = 60f;

    [Header("Camera Lookup")]
    public string fallbackCameraObjectName = "ARCamera";

    [Header("Device Sensors (extra CSV)")]
    [Tooltip("Logs raw device sensors (accel/gyro/compass) to an extra CSV. Values are in device coordinates, not world.")]
    public bool logDeviceSensors = true;

    [Tooltip("Enables gyro + compass when session starts (recommended).")]
    public bool enableGyroAndCompass = true;

    private Transform targetTransform;
    private float sampleInterval;
    private float timer;
    private bool sessionRunning;

    private struct Sample
    {
        public string scene;
        public float t;
        public Vector3 pos;
        public Quaternion rot;
    }

    private struct DeviceSample
    {
        public string scene;
        public float t;

        public Vector3 accel;
        public DeviceOrientation deviceOrientation;

        // Gyro (device)
        public Vector3 gyroRotationRate;
        public Vector3 gyroRotationRateUnbiased;
        public Vector3 gyroGravity;
        public Vector3 gyroUserAcceleration;
        public Quaternion gyroAttitude;

        // Compass (device)
        public float compassTrueHeading;
        public float compassMagneticHeading;
        public float compassHeadingAccuracy;
        public Vector3 compassRawVector;
        public bool compassEnabled;
    }

    private readonly List<Sample> samples = new List<Sample>(20000);
    private readonly List<DeviceSample> deviceSamples = new List<DeviceSample>(20000);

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
        sampleInterval = 1f / Mathf.Max(1f, samplingRate);
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        ResolveTarget();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        targetTransform = null;
        ResolveTarget();
    }

    public void OnSessionStart(StudySession session)
    {
        sessionRunning = true;
        samples.Clear();
        deviceSamples.Clear();
        timer = 0f;

        ResolveTarget();

        if (logDeviceSensors && enableGyroAndCompass)
            TryEnableSensors();

        Debug.Log("[ARCameraPathRecorder] Session START");
    }

    public void OnSessionStop(StudySession session)
    {
        sessionRunning = false;

        // Old CSV stays the same; we only append new columns at the end
        SaveCsv(session, "STOP");

        // New extra CSV
        if (logDeviceSensors)
            SaveDeviceSensorsCsv(session, "STOP");

        Debug.Log("[ARCameraPathRecorder] Session STOP");
    }

    private void FixedUpdate()
    {
        if (!sessionRunning || StudySession.Instance == null || !StudySession.Instance.IsRunning)
            return;

        if (targetTransform == null) ResolveTarget();
        if (targetTransform == null) return;

        timer += Time.fixedDeltaTime;
        if (timer < sampleInterval) return;
        timer = 0f;

        string sceneName = SceneManager.GetActiveScene().name;
        float t = StudySession.Instance.ElapsedSeconds;

        // Existing camera path logging
        samples.Add(new Sample
        {
            scene = sceneName,
            t = t,
            pos = targetTransform.position,
            rot = targetTransform.rotation
        });

        // Extra raw device sensors
        if (logDeviceSensors)
        {
            DeviceSample ds = new DeviceSample
            {
                scene = sceneName,
                t = t,
                accel = Input.acceleration,
                deviceOrientation = Input.deviceOrientation,

                gyroRotationRate = Vector3.zero,
                gyroRotationRateUnbiased = Vector3.zero,
                gyroGravity = Vector3.zero,
                gyroUserAcceleration = Vector3.zero,
                gyroAttitude = Quaternion.identity,

                compassTrueHeading = float.NaN,
                compassMagneticHeading = float.NaN,
                compassHeadingAccuracy = float.NaN,
                compassRawVector = Vector3.zero,
                compassEnabled = false
            };

            if (SystemInfo.supportsGyroscope)
            {
                Gyroscope g = Input.gyro; // struct, always exists
                ds.gyroRotationRate = g.rotationRate;
                ds.gyroRotationRateUnbiased = g.rotationRateUnbiased;
                ds.gyroGravity = g.gravity;
                ds.gyroUserAcceleration = g.userAcceleration;
                ds.gyroAttitude = g.attitude;
            }

            // No SystemInfo.supportsCompass in many Unity versions.
            // We just check whether compass is enabled and read it if so.
            try
            {
                ds.compassEnabled = Input.compass.enabled;
                if (ds.compassEnabled)
                {
                    Compass c = Input.compass;
                    ds.compassTrueHeading = c.trueHeading;
                    ds.compassMagneticHeading = c.magneticHeading;
                    ds.compassHeadingAccuracy = c.headingAccuracy;
                    ds.compassRawVector = c.rawVector;
                }
            }
            catch
            {
                ds.compassEnabled = false;
            }

            deviceSamples.Add(ds);
        }
    }

    private void TryEnableSensors()
    {
        if (SystemInfo.supportsGyroscope)
            Input.gyro.enabled = true;

        // Compass enable can exist even if hardware doesn't, values may stay default.
        try
        {
            Input.compass.enabled = true;
        }
        catch
        {
            // ignore
        }
    }

    private void ResolveTarget()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            targetTransform = cam.transform;
            return;
        }

        GameObject go = GameObject.Find(fallbackCameraObjectName);
        if (go != null)
        {
            var c = go.GetComponentInChildren<Camera>();
            if (c != null) targetTransform = c.transform;
            else targetTransform = go.transform;
        }
    }

    // OLD CSV: unchanged columns first; new columns appended
    private void SaveCsv(StudySession session, string reason)
    {
        if (session == null) return;

        string participant = session.ParticipantName;
        string fileName = $"{SanitizeForFilename(participant)}_camera_path.csv";
        string path = (StudySession.Instance != null)
            ? StudySession.Instance.GetParticipantFilePath(fileName)
            : Path.Combine(Application.persistentDataPath, fileName);

        var sb = new StringBuilder(64 * 1024);

        sb.AppendLine(
            "participant,sessionStartUtc,sessionStopUtc,saveReason,scene,t_seconds,x,y,z,qx,qy,qz,qw," +
            "sampleUtcFromStart,sampleUnixMsFromStart,sessionStartUnixMs,sessionStopUnixMs"
        );

        string startIso = session.SessionStartUtc.ToString("o", CultureInfo.InvariantCulture);
        string stopIso = session.SessionStopUtc.ToString("o", CultureInfo.InvariantCulture);

        long startUnix = StudySession.ToUnixMs(session.SessionStartUtc);
        long stopUnix = StudySession.ToUnixMs(session.SessionStopUtc);

        for (int i = 0; i < samples.Count; i++)
        {
            var s = samples[i];

            DateTime utcFromStart = session.GetUtcFromElapsedSeconds(s.t);
            string utcFromStartIso = utcFromStart.ToString("o", CultureInfo.InvariantCulture);
            long unixFromStart = StudySession.ToUnixMs(utcFromStart);

            sb.Append(EscapeCsv(participant)).Append(",");
            sb.Append(EscapeCsv(startIso)).Append(",");
            sb.Append(EscapeCsv(stopIso)).Append(",");
            sb.Append(EscapeCsv(reason)).Append(",");
            sb.Append(EscapeCsv(s.scene)).Append(",");
            sb.Append(s.t.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(s.pos.x.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(s.pos.y.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(s.pos.z.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(s.rot.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(s.rot.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(s.rot.z.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(s.rot.w.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(EscapeCsv(utcFromStartIso)).Append(",");
            sb.Append(unixFromStart.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(startUnix.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(stopUnix.ToString(CultureInfo.InvariantCulture));

            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        Debug.Log($"[ARCameraPathRecorder] Saved: {path} (samples={samples.Count})");
    }

    // NEW CSV: raw device sensors, appended timestamps
    private void SaveDeviceSensorsCsv(StudySession session, string reason)
    {
        if (session == null) return;

        string participant = session.ParticipantName;
        string fileName = $"{SanitizeForFilename(participant)}_device_sensors.csv";
        string path = (StudySession.Instance != null)
            ? StudySession.Instance.GetParticipantFilePath(fileName)
            : Path.Combine(Application.persistentDataPath, fileName);

        var sb = new StringBuilder(64 * 1024);

        sb.AppendLine(
            "participant,sessionStartUtc,sessionStopUtc,saveReason,scene,t_seconds," +
            "accel_x,accel_y,accel_z," +
            "gyroRotRate_x,gyroRotRate_y,gyroRotRate_z," +
            "gyroRotRateUnbiased_x,gyroRotRateUnbiased_y,gyroRotRateUnbiased_z," +
            "gyroGravity_x,gyroGravity_y,gyroGravity_z," +
            "gyroUserAccel_x,gyroUserAccel_y,gyroUserAccel_z," +
            "gyroAtt_qx,gyroAtt_qy,gyroAtt_qz,gyroAtt_qw," +
            "compassEnabled,compass_trueHeading,compass_magneticHeading,compass_headingAccuracy," +
            "compassRaw_x,compassRaw_y,compassRaw_z," +
            "deviceOrientation," +
            "sampleUtcFromStart,sampleUnixMsFromStart,sessionStartUnixMs,sessionStopUnixMs"
        );

        string startIso = session.SessionStartUtc.ToString("o", CultureInfo.InvariantCulture);
        string stopIso = session.SessionStopUtc.ToString("o", CultureInfo.InvariantCulture);

        long startUnix = StudySession.ToUnixMs(session.SessionStartUtc);
        long stopUnix = StudySession.ToUnixMs(session.SessionStopUtc);

        for (int i = 0; i < deviceSamples.Count; i++)
        {
            var d = deviceSamples[i];

            DateTime utcFromStart = session.GetUtcFromElapsedSeconds(d.t);
            string utcFromStartIso = utcFromStart.ToString("o", CultureInfo.InvariantCulture);
            long unixFromStart = StudySession.ToUnixMs(utcFromStart);

            sb.Append(EscapeCsv(participant)).Append(",");
            sb.Append(EscapeCsv(startIso)).Append(",");
            sb.Append(EscapeCsv(stopIso)).Append(",");
            sb.Append(EscapeCsv(reason)).Append(",");
            sb.Append(EscapeCsv(d.scene)).Append(",");
            sb.Append(d.t.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(d.accel.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.accel.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.accel.z.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(d.gyroRotationRate.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroRotationRate.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroRotationRate.z.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(d.gyroRotationRateUnbiased.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroRotationRateUnbiased.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroRotationRateUnbiased.z.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(d.gyroGravity.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroGravity.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroGravity.z.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(d.gyroUserAcceleration.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroUserAcceleration.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroUserAcceleration.z.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(d.gyroAttitude.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroAttitude.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroAttitude.z.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.gyroAttitude.w.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(d.compassEnabled ? "1" : "0").Append(",");
            sb.Append(FormatFloatOrNa(d.compassTrueHeading)).Append(",");
            sb.Append(FormatFloatOrNa(d.compassMagneticHeading)).Append(",");
            sb.Append(FormatFloatOrNa(d.compassHeadingAccuracy)).Append(",");

            sb.Append(d.compassRawVector.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.compassRawVector.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(d.compassRawVector.z.ToString("0.000000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(EscapeCsv(d.deviceOrientation.ToString())).Append(",");

            sb.Append(EscapeCsv(utcFromStartIso)).Append(",");
            sb.Append(unixFromStart.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(startUnix.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(stopUnix.ToString(CultureInfo.InvariantCulture));

            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        Debug.Log($"[ARCameraPathRecorder] Saved: {path} (deviceSamples={deviceSamples.Count})");
    }

    private static string FormatFloatOrNa(float v)
    {
        if (float.IsNaN(v) || float.IsInfinity(v)) return "NaN";
        return v.ToString("0.000000", CultureInfo.InvariantCulture);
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
}

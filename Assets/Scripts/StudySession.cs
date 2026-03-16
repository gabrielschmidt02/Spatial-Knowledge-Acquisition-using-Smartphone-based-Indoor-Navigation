using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public interface IStudySessionModule
{
    void OnSessionStart(StudySession session);
    void OnSessionStop(StudySession session);
}

[DefaultExecutionOrder(-1000)]
public class StudySession : MonoBehaviour
{
    public static StudySession Instance { get; private set; }

    [Header("Participant")]
    [SerializeField] private string participantName = "TestPerson";

    // Wird ab Session-Start gesetzt, damit der Name während der Session nicht mehr geändert werden kann.
    private bool participantNameLocked = false;

    public string ParticipantName
    {
        get => participantName;
        set
        {
            if (isRunning && participantNameLocked)
            {
                Debug.LogWarning($"[StudySession] Ignored ParticipantName change while session running. Locked name={participantName}");
                return;
            }

            participantName = string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();
        }
    }

    [Header("Session State (read-only)")]
    [SerializeField] private bool isRunning = false;
    public bool IsRunning => isRunning;

    public DateTime SessionStartUtc { get; private set; }
    public DateTime SessionStopUtc { get; private set; }

    // NEW: numeric timestamps for easier matching across datasets
    public long SessionStartUnixMs { get; private set; }
    public long SessionStopUnixMs { get; private set; }

    private float sessionStartRealtime;
    public float ElapsedSeconds => isRunning ? (Time.realtimeSinceStartup - sessionStartRealtime) : 0f;

    private const string Key = "ParticipantName";

    private bool stoppingOrQuitting = false;

    private struct SceneLogRow
    {
        public string eventType;
        public string scene;
        public float t;
        public string utcIso;     // actual event UTC
        public long utcUnixMs;    // actual event unix ms
    }

    private readonly List<SceneLogRow> sceneLog = new List<SceneLogRow>(256);
    private readonly List<IStudySessionModule> modules = new List<IStudySessionModule>(16);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        participantNameLocked = false;
        participantName = PlayerPrefs.GetString(Key, participantName);

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void OnApplicationQuit()
    {
        if (isRunning && !stoppingOrQuitting)
            StopSessionInternal(quitAfter: false);
    }

    private void OnDestroy()
    {
        if (isRunning && !stoppingOrQuitting)
            StopSessionInternal(quitAfter: false);

        if (Instance == this) Instance = null;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
    }

    public void SaveParticipant()
    {
        PlayerPrefs.SetString(Key, participantName);
        PlayerPrefs.Save();
    }

    public void RegisterModule(IStudySessionModule m)
    {
        if (m == null) return;
        if (!modules.Contains(m)) modules.Add(m);
    }

    public void UnregisterModule(IStudySessionModule m)
    {
        if (m == null) return;
        modules.Remove(m);
    }

    public string GetParticipantFolderPath()
    {
        string safe = SanitizeForFilename(ParticipantName);
        string dir = Path.Combine(Application.persistentDataPath, safe);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        return dir;
    }

    public string GetParticipantFilePath(string fileName)
    {
        return Path.Combine(GetParticipantFolderPath(), fileName);
    }

    // NEW: stable conversion helpers (from session start + t_seconds)
    public DateTime GetUtcFromElapsedSeconds(float tSeconds)
    {
        return SessionStartUtc.AddSeconds((double)tSeconds);
    }

    public long GetUnixMsFromElapsedSeconds(float tSeconds)
    {
        return new DateTimeOffset(GetUtcFromElapsedSeconds(tSeconds)).ToUnixTimeMilliseconds();
    }

    public static long ToUnixMs(DateTime utc)
    {
        return new DateTimeOffset(utc).ToUnixTimeMilliseconds();
    }

    public void StartSession()
    {
        if (isRunning) return;

        // Name ist hier bereits vom UI gesetzt (oder Inspector/PlayerPrefs).
        SaveParticipant();

        isRunning = true;
        stoppingOrQuitting = false;

        // Ab hier: Name ist "eingefroren" für die gesamte Session.
        participantNameLocked = true;

        SessionStartUtc = DateTime.UtcNow;
        SessionStartUnixMs = ToUnixMs(SessionStartUtc);

        sessionStartRealtime = Time.realtimeSinceStartup;

        _ = GetParticipantFolderPath();

        sceneLog.Clear();
        LogSceneEvent("SESSION_START", SceneManager.GetActiveScene().name);

        for (int i = 0; i < modules.Count; i++)
        {
            var m = modules[i];
            if (m == null) continue;

            try { m.OnSessionStart(this); }
            catch (Exception e) { Debug.LogError($"[StudySession][ModuleStartError] {m.GetType().Name} {e.Message}"); }
        }

        Debug.Log($"[StudySession] START participant={ParticipantName} utc={SessionStartUtc:o}");
    }

    public void StopSessionAndQuit()
    {
        StopSessionInternal(quitAfter: true);
    }

    private void StopSessionInternal(bool quitAfter)
    {
        if (stoppingOrQuitting) return;
        stoppingOrQuitting = true;

        if (!isRunning)
        {
            if (quitAfter) QuitNow();
            return;
        }

        isRunning = false;
        SessionStopUtc = DateTime.UtcNow;
        SessionStopUnixMs = ToUnixMs(SessionStopUtc);

        LogSceneEvent("SESSION_STOP", SceneManager.GetActiveScene().name);

        for (int i = 0; i < modules.Count; i++)
        {
            var m = modules[i];
            if (m == null) continue;

            try { m.OnSessionStop(this); }
            catch (Exception e) { Debug.LogError($"[StudySession][ModuleStopError] {m.GetType().Name} {e.Message}"); }
        }

        SaveSceneLogCsv();

        // Nach Stop darf man wieder für eine neue Session den Namen ändern (im Editor z.B.)
        participantNameLocked = false;

        Debug.Log($"[StudySession] STOP utc={SessionStopUtc:o}");

        if (quitAfter) QuitNow();
    }

    private void QuitNow()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!isRunning) return;
        LogSceneEvent("SCENE_LOADED", scene.name);
    }

    private void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        if (!isRunning) return;
        LogSceneEvent("SCENE_ACTIVE_CHANGED", $"{oldScene.name} -> {newScene.name}");
    }

    private void LogSceneEvent(string type, string sceneName)
    {
        DateTime utcNow = DateTime.UtcNow;

        sceneLog.Add(new SceneLogRow
        {
            eventType = type,
            scene = sceneName,
            t = Time.realtimeSinceStartup - sessionStartRealtime,
            utcIso = utcNow.ToString("o", CultureInfo.InvariantCulture),
            utcUnixMs = ToUnixMs(utcNow)
        });
    }

    private void SaveSceneLogCsv()
    {
        string fileName = $"{SanitizeForFilename(ParticipantName)}_session_log.csv";
        string path = GetParticipantFilePath(fileName);

        var sb = new StringBuilder(32 * 1024);

        // Keep old columns; append new numeric/stable columns at the end.
        sb.AppendLine(
            "participant,sessionStartUtc,sessionStopUtc,eventUtc,eventType,scene,t_seconds," +
            "sessionStartUnixMs,sessionStopUnixMs,eventUnixMs,eventUtcFromStart,eventUnixMsFromStart"
        );

        string startIso = SessionStartUtc.ToString("o", CultureInfo.InvariantCulture);
        string stopIso = SessionStopUtc.ToString("o", CultureInfo.InvariantCulture);

        long startUnix = SessionStartUnixMs;
        long stopUnix = SessionStopUnixMs;

        for (int i = 0; i < sceneLog.Count; i++)
        {
            var r = sceneLog[i];

            DateTime utcFromStart = GetUtcFromElapsedSeconds(r.t);
            string utcFromStartIso = utcFromStart.ToString("o", CultureInfo.InvariantCulture);
            long unixFromStart = ToUnixMs(utcFromStart);

            sb.Append(EscapeCsv(ParticipantName)).Append(",");
            sb.Append(EscapeCsv(startIso)).Append(",");
            sb.Append(EscapeCsv(stopIso)).Append(",");
            sb.Append(EscapeCsv(r.utcIso)).Append(",");
            sb.Append(EscapeCsv(r.eventType)).Append(",");
            sb.Append(EscapeCsv(r.scene)).Append(",");
            sb.Append(r.t.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");

            sb.Append(startUnix.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(stopUnix.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(r.utcUnixMs.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(EscapeCsv(utcFromStartIso)).Append(",");
            sb.Append(unixFromStart.ToString(CultureInfo.InvariantCulture));

            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        Debug.Log($"[StudySession] Session log saved: {path}");
    }

    private static string EscapeCsv(string s)
    {
        if (s == null) return "";
        bool mustQuote = s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r");
        if (!mustQuote) return s;
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }

    public static string SanitizeForFilename(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "unknown";
        foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
        return value.Trim();
    }
}

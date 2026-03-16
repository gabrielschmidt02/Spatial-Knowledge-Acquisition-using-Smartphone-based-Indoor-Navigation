using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vuforia;
using TMPro;

public class VuforiaTrackingIntervalsLogger : MonoBehaviour, IStudySessionModule
{
    public enum Strictness
    {
        Strict,   // TRACKED (and optionally EXTENDED_TRACKED) only
        Medium,   // + LIMITED only if StatusInfo==NORMAL
        Lenient   // + LIMITED always
    }

    [Header("Sampling")]
    public float pollHz = 4f;

    [Header("Found definition")]
    public Strictness strictness = Strictness.Medium;

    [Tooltip("Count EXTENDED_TRACKED as found (in all strictness modes).")]
    public bool treatExtendedTrackedAsFound = true;

    [Header("Discovery")]
    public bool includeInactiveTargets = true;
    public float refreshTargetsEverySeconds = 2f;

    [Header("UI Hint (optional)")]
    [Tooltip("Root GameObject that contains BOTH background Image and TMP text. This will be toggled on/off together.")]
    public GameObject trackingLostRoot;

    public TextMeshProUGUI trackingLostText;

    [TextArea(2, 6)]
    public string trackingLostMessage = "Tracking lost. Point the camera to significant elements or the corridor to track again.";

    public bool hideTextWhenFound = true;

    [Header("Tutorial / UI gating")]
    [Tooltip("Before the user presses Start or Tutorial, no tracking UI will be shown.")]
    public bool requireUserInitiationForUi = true;

    [Tooltip("If true, after Start/Tutorial the UI can also show outside a running session (Tutorial mode).")]
    public bool allowUiOutsideSessionAfterArm = true;

    [Tooltip("Scene name considered as tutorial (UI allowed, logging disabled).")]
    public string tutorialSceneName = "StudyFirstSceneTutorial";

    [Header("Logging")]
    [Tooltip("If false, intervals are never recorded and no CSV is written.")]
    public bool enableIntervalLogging = true;

    [Tooltip("If true, interval logging will be disabled in the tutorial scene name (extra safety).")]
    public bool disableLoggingInTutorialScene = true;

    [Header("Debug")]
    public bool debugLogOnStateChange = false;

    [Header("Output")]
    public string outputFileNameOverride = "";

    private StudySession session;
    private bool active;                 // logging active (set in OnSessionStart)
    private bool uiArmed;                // set true by UI Start/Tutorial click
    private bool registeredWithSession;

    private Coroutine pollRoutine;
    private Coroutine ensureRegisterRoutine;

    private bool lastFoundAny;

    private bool inLostInterval;
    private float lostStartT;
    private string lostStartScene;
    private string lostStartUtcIso;

    private float nextRefreshT;
    private readonly List<AreaTargetBehaviour> targets = new List<AreaTargetBehaviour>(64);

    private bool loopAlive; // drives UI polling even without session

    private struct IntervalRow
    {
        public string participant;
        public string scene;
        public float lostStart;
        public float lostEnd;
        public float duration;
        public string startUtc;
        public string endUtc;
    }

    private readonly List<IntervalRow> intervals = new List<IntervalRow>(128);

    private void Awake()
    {
        ResolveUiRootIfNeeded();
        ForceHideTrackingUi();
    }

    private void OnEnable()
    {
        ResolveUiRootIfNeeded();
        ForceHideTrackingUi();

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (ensureRegisterRoutine != null) StopCoroutine(ensureRegisterRoutine);
        ensureRegisterRoutine = StartCoroutine(EnsureRegistered());

        loopAlive = true;
        RefreshTargets();
        lastFoundAny = ComputeFoundAny(out _);
        ApplyTrackingUi(lastFoundAny);

        nextRefreshT = Time.realtimeSinceStartup + Mathf.Max(0f, refreshTargetsEverySeconds);
        StartPolling();
    }

    private void OnDisable()
    {
        loopAlive = false;

        StopPolling();
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (registeredWithSession && StudySession.Instance != null)
            StudySession.Instance.UnregisterModule(this);

        registeredWithSession = false;

        if (ensureRegisterRoutine != null)
        {
            StopCoroutine(ensureRegisterRoutine);
            ensureRegisterRoutine = null;
        }

        ForceHideTrackingUi();
    }

    private IEnumerator EnsureRegistered()
    {
        const float timeout = 6f;
        float start = Time.realtimeSinceStartup;

        while (!registeredWithSession && (Time.realtimeSinceStartup - start) < timeout)
        {
            var s = StudySession.Instance != null ? StudySession.Instance : FindObjectOfType<StudySession>();
            if (s != null)
            {
                s.RegisterModule(this);
                registeredWithSession = true;
                yield break;
            }
            yield return new WaitForSeconds(0.2f);
        }
    }

    public void NotifyUserInitiated()
    {
        uiArmed = true;

        RefreshTargets();
        bool foundAny = ComputeFoundAny(out _);
        ApplyTrackingUi(foundAny);
        lastFoundAny = foundAny;
    }

    public void OnSessionStart(StudySession s)
    {
        session = s;
        active = true;

        uiArmed = true;

        intervals.Clear();
        inLostInterval = false;

        RefreshTargets();

        lastFoundAny = ComputeFoundAny(out string foundSummary);
        ApplyTrackingUi(lastFoundAny);

        nextRefreshT = Time.realtimeSinceStartup + Mathf.Max(0f, refreshTargetsEverySeconds);

        if (debugLogOnStateChange)
            Debug.Log($"[VuforiaTrackingIntervalsLogger] START strictness={strictness} targets={targets.Count} foundAny={lastFoundAny} found={foundSummary}");
    }

    public void OnSessionStop(StudySession s)
    {
        if (!active) return;

        if (inLostInterval && session != null)
            CloseLostInterval(session.ElapsedSeconds, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));

        ForceHideTrackingUi();

        if (enableIntervalLogging)
            SaveCsv();

        active = false;

        if (debugLogOnStateChange)
            Debug.Log("[VuforiaTrackingIntervalsLogger] STOP. CSV saved.");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshTargets();
        bool foundAny = ComputeFoundAny(out string foundSummary);
        ApplyTrackingUi(foundAny);

        if (!active || session == null || !session.IsRunning) { lastFoundAny = foundAny; return; }
        if (!IsLoggingAllowedNow()) { lastFoundAny = foundAny; return; }

        if (foundAny != lastFoundAny)
        {
            lastFoundAny = foundAny;
            HandleTransition(foundAny);

            if (debugLogOnStateChange)
                Debug.Log($"[VuforiaTrackingIntervalsLogger] SceneLoaded state change foundAny={foundAny} found={foundSummary}");
        }
    }

    private void StartPolling()
    {
        StopPolling();
        pollRoutine = StartCoroutine(PollLoop());
    }

    private void StopPolling()
    {
        if (pollRoutine != null)
        {
            StopCoroutine(pollRoutine);
            pollRoutine = null;
        }
    }

    private IEnumerator PollLoop()
    {
        float wait = pollHz <= 0f ? 0.25f : (1f / pollHz);

        while (loopAlive)
        {
            if (refreshTargetsEverySeconds > 0f && Time.realtimeSinceStartup >= nextRefreshT)
            {
                RefreshTargets();
                nextRefreshT = Time.realtimeSinceStartup + refreshTargetsEverySeconds;
            }

            bool foundAny = ComputeFoundAny(out string foundSummary);
            ApplyTrackingUi(foundAny);

            if (active && session != null && session.IsRunning && IsLoggingAllowedNow())
            {
                if (foundAny != lastFoundAny)
                {
                    lastFoundAny = foundAny;
                    HandleTransition(foundAny);

                    if (debugLogOnStateChange)
                        Debug.Log($"[VuforiaTrackingIntervalsLogger] State change foundAny={foundAny} found={foundSummary}");
                }
            }
            else
            {
                lastFoundAny = foundAny;
            }

            yield return new WaitForSeconds(wait);
        }

        ForceHideTrackingUi();
    }

    private bool IsLoggingAllowedNow()
    {
        if (!enableIntervalLogging) return false;

        if (disableLoggingInTutorialScene && !string.IsNullOrWhiteSpace(tutorialSceneName))
        {
            if (SceneManager.GetActiveScene().name == tutorialSceneName)
                return false;
        }

        return true;
    }

    private void RefreshTargets()
    {
        targets.Clear();

        if (includeInactiveTargets)
        {
            var found = Resources.FindObjectsOfTypeAll<AreaTargetBehaviour>();
            for (int i = 0; i < found.Length; i++)
            {
                var t = found[i];
                if (t == null) continue;
                if (!t.gameObject.scene.IsValid()) continue;
                targets.Add(t);
            }
        }
        else
        {
            targets.AddRange(FindObjectsOfType<AreaTargetBehaviour>(false));
        }

        for (int i = targets.Count - 1; i >= 0; i--)
            if (targets[i] == null) targets.RemoveAt(i);
    }

    private bool ComputeFoundAny(out string foundSummary)
    {
        foundSummary = "";

        if (targets.Count == 0) return false;

        StringBuilder sb = debugLogOnStateChange ? new StringBuilder(256) : null;

        for (int i = 0; i < targets.Count; i++)
        {
            var t = targets[i];
            if (t == null) continue;
            if (!t.gameObject.activeInHierarchy) continue;

            var st = t.TargetStatus;
            bool found = IsFound(st);

            if (found)
            {
                if (sb != null)
                    sb.Append(t.name).Append(":").Append(st.Status).Append("/").Append(st.StatusInfo).Append(" | ");
                else
                    return true;
            }
        }

        if (sb != null)
        {
            foundSummary = sb.ToString();
            return foundSummary.Length > 0;
        }

        return false;
    }

    private bool IsFound(TargetStatus st)
    {
        if (st.Status == Status.TRACKED) return true;
        if (treatExtendedTrackedAsFound && st.Status == Status.EXTENDED_TRACKED) return true;

        if (st.Status == Status.LIMITED)
        {
            switch (strictness)
            {
                case Strictness.Strict:
                    return false;
                case Strictness.Medium:
                    return st.StatusInfo == StatusInfo.NORMAL;
                case Strictness.Lenient:
                    return true;
            }
        }

        return false;
    }

    private void HandleTransition(bool foundAnyNow)
    {
        float t = session.ElapsedSeconds;
        string utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        string scene = SceneManager.GetActiveScene().name;

        if (!foundAnyNow)
        {
            inLostInterval = true;
            lostStartT = t;
            lostStartScene = scene;
            lostStartUtcIso = utc;
        }
        else
        {
            if (inLostInterval)
                CloseLostInterval(t, utc);
        }
    }

    private void ApplyTrackingUi(bool foundAny)
    {
        ResolveUiRootIfNeeded();

        if (requireUserInitiationForUi && !uiArmed)
        {
            SetTrackingUiVisible(false);
            return;
        }

        bool sessionRunning = (session != null && session.IsRunning);

        if (!sessionRunning)
        {
            if (!allowUiOutsideSessionAfterArm) { SetTrackingUiVisible(false); return; }
            if (string.IsNullOrWhiteSpace(tutorialSceneName) || SceneManager.GetActiveScene().name != tutorialSceneName)
            {
                SetTrackingUiVisible(false);
                return;
            }
        }

        if (!foundAny)
        {
            if (trackingLostText != null && !string.IsNullOrWhiteSpace(trackingLostMessage))
                trackingLostText.text = trackingLostMessage;

            SetTrackingUiVisible(true);
        }
        else
        {
            if (hideTextWhenFound)
                SetTrackingUiVisible(false);
        }
    }

    private void SetTrackingUiVisible(bool visible)
    {
        if (trackingLostRoot != null)
        {
            trackingLostRoot.SetActive(visible);

            if (visible && trackingLostText != null && !trackingLostText.gameObject.activeSelf)
                trackingLostText.gameObject.SetActive(true);

            return;
        }

        if (trackingLostText != null)
            trackingLostText.gameObject.SetActive(visible);
    }

    private void ForceHideTrackingUi()
    {
        if (trackingLostRoot != null)
        {
            trackingLostRoot.SetActive(false);
            return;
        }

        if (trackingLostText != null)
            trackingLostText.gameObject.SetActive(false);
    }

    private void ResolveUiRootIfNeeded()
    {
        if (trackingLostRoot == null && trackingLostText != null && trackingLostText.transform.parent != null)
            trackingLostRoot = trackingLostText.transform.parent.gameObject;
    }

    private void CloseLostInterval(float endT, string endUtcIso)
    {
        float dur = Mathf.Max(0f, endT - lostStartT);

        intervals.Add(new IntervalRow
        {
            participant = session != null ? session.ParticipantName : "unknown",
            scene = lostStartScene,
            lostStart = lostStartT,
            lostEnd = endT,
            duration = dur,
            startUtc = lostStartUtcIso,
            endUtc = endUtcIso
        });

        inLostInterval = false;
    }

    private void SaveCsv()
    {
        if (session == null)
        {
            Debug.LogError("[VuforiaTrackingIntervalsLogger] Cannot save: StudySession is null.");
            return;
        }

        string fileName = string.IsNullOrWhiteSpace(outputFileNameOverride)
            ? $"{StudySession.SanitizeForFilename(session.ParticipantName)}_vuforia_tracking_intervals.csv"
            : outputFileNameOverride;

        string path = session.GetParticipantFilePath(fileName);

        string sessionStartIso = session.SessionStartUtc.ToString("o", CultureInfo.InvariantCulture);
        string sessionStopIso = session.SessionStopUtc.ToString("o", CultureInfo.InvariantCulture);
        long sessionStartUnix = StudySession.ToUnixMs(session.SessionStartUtc);
        long sessionStopUnix = StudySession.ToUnixMs(session.SessionStopUtc);

        var sb = new StringBuilder(16 * 1024);

        // Keep old columns first, append extra timebase columns
        sb.AppendLine(
            "participant,scene,lost_start_s,lost_end_s,duration_s,startUtc,endUtc," +
            "startUnixMs,endUnixMs,startUtcFromStart,endUtcFromStart,startUnixMsFromStart,endUnixMsFromStart," +
            "sessionStartUtc,sessionStopUtc,sessionStartUnixMs,sessionStopUnixMs"
        );

        for (int i = 0; i < intervals.Count; i++)
        {
            var r = intervals[i];

            // Parse existing iso times -> unix ms (robust, but still cheap at this scale)
            long startUnix = TryParseIsoToUnixMs(r.startUtc);
            long endUnix = TryParseIsoToUnixMs(r.endUtc);

            DateTime startFromStart = session.GetUtcFromElapsedSeconds(r.lostStart);
            DateTime endFromStart = session.GetUtcFromElapsedSeconds(r.lostEnd);

            string startFromStartIso = startFromStart.ToString("o", CultureInfo.InvariantCulture);
            string endFromStartIso = endFromStart.ToString("o", CultureInfo.InvariantCulture);

            long startFromStartUnix = StudySession.ToUnixMs(startFromStart);
            long endFromStartUnix = StudySession.ToUnixMs(endFromStart);

            sb.Append(EscapeCsv(r.participant)).Append(",");
            sb.Append(EscapeCsv(r.scene)).Append(",");
            sb.Append(r.lostStart.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(r.lostEnd.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(r.duration.ToString("0.000", CultureInfo.InvariantCulture)).Append(",");
            sb.Append(EscapeCsv(r.startUtc)).Append(",");
            sb.Append(EscapeCsv(r.endUtc)).Append(",");

            sb.Append(startUnix.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(endUnix.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(EscapeCsv(startFromStartIso)).Append(",");
            sb.Append(EscapeCsv(endFromStartIso)).Append(",");
            sb.Append(startFromStartUnix.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(endFromStartUnix.ToString(CultureInfo.InvariantCulture)).Append(",");

            sb.Append(EscapeCsv(sessionStartIso)).Append(",");
            sb.Append(EscapeCsv(sessionStopIso)).Append(",");
            sb.Append(sessionStartUnix.ToString(CultureInfo.InvariantCulture)).Append(",");
            sb.Append(sessionStopUnix.ToString(CultureInfo.InvariantCulture));

            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        Debug.Log($"[VuforiaTrackingIntervalsLogger] Saved intervals: {path}");
    }

    private static long TryParseIsoToUnixMs(string isoUtc)
    {
        if (string.IsNullOrWhiteSpace(isoUtc)) return -1;

        // Most of your strings are DateTime "o" with trailing Z.
        if (DateTime.TryParse(isoUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime dt))
            return StudySession.ToUnixMs(dt);

        // Fallback: DateTimeOffset parse
        if (DateTimeOffset.TryParse(isoUtc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset dto))
            return dto.ToUnixTimeMilliseconds();

        return -1;
    }

    private static string EscapeCsv(string s)
    {
        if (s == null) return "";
        bool mustQuote = s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r");
        if (!mustQuote) return s;
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }
}

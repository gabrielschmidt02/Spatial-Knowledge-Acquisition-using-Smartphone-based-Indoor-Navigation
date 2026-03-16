using UnityEngine;
using UnityEngine.UI;

public class StartScreenBlackout : MonoBehaviour
{
    [Header("UI Overlay (full screen Image/Panel)")]
    [SerializeField] private Graphic blackoutGraphic; // Image, RawImage, etc.

    [Range(0f, 1f)]
    [SerializeField] private float blackoutAlpha = 0.95f;

    [Header("Optional fade")]
    [SerializeField] private bool smoothFade = true;

    [SerializeField] private float fadeSpeed = 8f;

    private bool lastRunning;

    private void Awake()
    {
        lastRunning = IsRunning();
        ApplyImmediate(lastRunning);
    }

    private void Update()
    {
        bool running = IsRunning();
        if (running != lastRunning)
        {
            lastRunning = running;
            if (!smoothFade) ApplyImmediate(running);
        }

        if (smoothFade)
            ApplySmooth(running);
    }

    private bool IsRunning()
    {
        return StudySession.Instance != null && StudySession.Instance.IsRunning;
    }

    private void ApplyImmediate(bool running)
    {
        if (blackoutGraphic == null) return;

        var c = blackoutGraphic.color;
        c.a = running ? 0f : blackoutAlpha;
        blackoutGraphic.color = c;

        // Wenn die Session läuft, Overlay komplett deaktivieren (Performance + keine Raycasts)
        blackoutGraphic.gameObject.SetActive(!running);
    }

    private void ApplySmooth(bool running)
    {
        if (blackoutGraphic == null) return;

        // Wenn wir einblenden müssen, aktivieren
        if (!running && !blackoutGraphic.gameObject.activeSelf)
            blackoutGraphic.gameObject.SetActive(true);

        float target = running ? 0f : blackoutAlpha;

        var c = blackoutGraphic.color;
        c.a = Mathf.MoveTowards(c.a, target, Time.unscaledDeltaTime * fadeSpeed);
        blackoutGraphic.color = c;

        // Wenn komplett transparent, deaktivieren
        if (running && c.a <= 0.0001f)
            blackoutGraphic.gameObject.SetActive(false);
    }
}

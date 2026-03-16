using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LoadingOverlayController : MonoBehaviour
{
    public static LoadingOverlayController Instance { get; private set; }

    [Header("UI")]
    [Tooltip("Panel/Root, das sichtbar sein soll (Background, Spinner, etc.).")]
    public GameObject loadingRoot;

    [Tooltip("Optional: Text im Panel.")]
    public TextMeshProUGUI loadingText;

    [TextArea(2, 4)]
    public string defaultMessage = "Loading...";

    [Tooltip("Minimale Anzeigezeit, damit es nicht nur kurz flackert.")]
    public float minVisibleSeconds = 0.25f;

    private float shownAtRealtime = -1f;
    private Coroutine hideRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        SetVisible(false);
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public void Show(string message = null)
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        if (loadingText != null)
            loadingText.text = string.IsNullOrWhiteSpace(message) ? defaultMessage : message;

        shownAtRealtime = Time.realtimeSinceStartup;
        SetVisible(true);
    }

    public void Hide()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
        hideRoutine = StartCoroutine(HideAfterMinTime());
    }

    private IEnumerator HideAfterMinTime()
    {
        float remaining = Mathf.Max(0f, minVisibleSeconds - (Time.realtimeSinceStartup - shownAtRealtime));
        if (remaining > 0f)
            yield return new WaitForSecondsRealtime(remaining);

        SetVisible(false);
        hideRoutine = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Wenn irgendeine Szene geladen wurde, Overlay wieder ausblenden.
        // Das ist genau dein "kommt wenn Szene geladen wird / bevorsteht" Use Case.
        Hide();
    }

    private void SetVisible(bool visible)
    {
        if (loadingRoot != null)
            loadingRoot.SetActive(visible);
        else if (loadingText != null)
            loadingText.gameObject.SetActive(visible);
    }
}

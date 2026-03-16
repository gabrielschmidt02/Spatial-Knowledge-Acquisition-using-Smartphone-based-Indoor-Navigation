using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class StudySessionUI : MonoBehaviour
{
    [Header("Assign in Inspector")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button stopButton;
    [SerializeField] private Button tutorialButton;

    [Header("UI Root (hide in tutorial)")]
    [SerializeField] private GameObject studyUiRoot;

    [Header("Tutorial")]
    [SerializeField] private string tutorialSceneName = "StudyFirstSceneTutorial";
    [SerializeField] private bool allowTutorialWhileRunning = false;
    [SerializeField] private bool hideStudyUiInTutorialScene = true;

    [Header("Participant Name UI")]
    [SerializeField] private TMP_InputField participantNameInput;
    [SerializeField] private GameObject participantNameContainer;

    private void OnEnable()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(OnStartClicked);
            startButton.onClick.AddListener(OnStartClicked);
        }

        if (stopButton != null)
        {
            stopButton.onClick.RemoveListener(OnStopClicked);
            stopButton.onClick.AddListener(OnStopClicked);
        }

        if (tutorialButton != null)
        {
            tutorialButton.onClick.RemoveListener(OnTutorialClicked);
            tutorialButton.onClick.AddListener(OnTutorialClicked);
        }

        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;

        ApplySceneUiRules(SceneManager.GetActiveScene().name);
        ApplyVisibility();
    }

    private void OnDisable()
    {
        if (startButton != null) startButton.onClick.RemoveListener(OnStartClicked);
        if (stopButton != null) stopButton.onClick.RemoveListener(OnStopClicked);
        if (tutorialButton != null) tutorialButton.onClick.RemoveListener(OnTutorialClicked);

        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
    }

    private void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        ApplySceneUiRules(newScene.name);
        ApplyVisibility();
    }

    private void ApplySceneUiRules(string activeSceneName)
    {
        if (!hideStudyUiInTutorialScene) return;

        bool isTutorialScene = !string.IsNullOrWhiteSpace(tutorialSceneName) && activeSceneName == tutorialSceneName;

        if (studyUiRoot != null)
            studyUiRoot.SetActive(!isTutorialScene);
    }

    private void NotifyTrackingUiCanStart()
    {
        // Inform all VuforiaTrackingIntervalsLogger instances (even inactive)
        var loggers = FindObjectsOfType<VuforiaTrackingIntervalsLogger>(true);
        for (int i = 0; i < loggers.Length; i++)
        {
            if (loggers[i] != null)
                loggers[i].NotifyUserInitiated();
        }
    }

    private void OnStartClicked()
    {
        if (StudySession.Instance == null)
        {
            Debug.LogError("[StudySessionUI] StudySession.Instance is null.");
            return;
        }

        // Gate UI now (from this moment tracking hints are allowed)
        NotifyTrackingUiCanStart();

        // Name übernehmen
        if (participantNameInput != null)
        {
            string entered = participantNameInput.text != null ? participantNameInput.text.Trim() : "";
            if (!string.IsNullOrWhiteSpace(entered))
                StudySession.Instance.ParticipantName = entered;
        }

        StudySession.Instance.StartSession();

        // Input deaktivieren
        if (participantNameContainer != null)
            participantNameContainer.SetActive(false);
        else if (participantNameInput != null)
            participantNameInput.gameObject.SetActive(false);

        ApplyVisibility();
    }

    private void OnStopClicked()
    {
        if (StudySession.Instance == null)
        {
            Debug.LogError("[StudySessionUI] StudySession.Instance is null.");
            return;
        }

        StudySession.Instance.StopSessionAndQuit();
    }

    private void OnTutorialClicked()
    {
        bool running = StudySession.Instance != null && StudySession.Instance.IsRunning;
        if (running && !allowTutorialWhileRunning)
            return;

        if (string.IsNullOrWhiteSpace(tutorialSceneName))
        {
            Debug.LogError("[StudySessionUI] tutorialSceneName is empty.");
            return;
        }

        // Gate UI now (from this moment tracking hints are allowed)
        NotifyTrackingUiCanStart();

        // Study overlay sofort weg
        if (hideStudyUiInTutorialScene && studyUiRoot != null)
            studyUiRoot.SetActive(false);

        SceneManager.LoadScene(tutorialSceneName, LoadSceneMode.Single);
    }

    private void ApplyVisibility()
    {
        // If tutorial scene is active and we hide the root, no need to toggle buttons
        if (hideStudyUiInTutorialScene && !string.IsNullOrWhiteSpace(tutorialSceneName))
        {
            string active = SceneManager.GetActiveScene().name;
            if (active == tutorialSceneName)
                return;
        }

        bool running = StudySession.Instance != null && StudySession.Instance.IsRunning;

        if (startButton != null) startButton.gameObject.SetActive(!running);
        if (stopButton != null) stopButton.gameObject.SetActive(running);
        if (tutorialButton != null) tutorialButton.gameObject.SetActive(!running);
    }
}

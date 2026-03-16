using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

[System.Serializable]
public class ReferencePointEntry
{
    public GameObject referencePoint; // Das GameObject
    public int targetScene;           // Die Szene, zu der gewechselt werden soll (1-based wie vorher)
}

public class SceneSwitchingWithoutModels : MonoBehaviour
{
    public ReferencePointEntry[] referencePoints; // Array im Inspector sichtbar
    public GameObject ARCam;
    public GameObject Locations;
    public TextMeshProUGUI text;
    public float deviationThreshold = 1.0f;

    [Header("Loading Overlay (optional)")]
    [TextArea(2, 4)]
    public string loadingMessage = "Loading next section...";

    private bool isLoading = false; // Prevent multiple calls

    void Start()
    {
        if (Locations != null)
            Locations.SetActive(true);
    }

    void Update()
    {
        if (isLoading) return; // Stop checking if scene is already loading
        if (referencePoints == null || referencePoints.Length == 0) return;
        if (ARCam == null) return;

        foreach (var entry in referencePoints)
        {
            if (entry.referencePoint == null) continue;

            float distance = Vector3.Distance(entry.referencePoint.transform.position, ARCam.transform.position);

            if (distance <= deviationThreshold)
            {
                int sceneIndex = Mathf.Max(0, entry.targetScene - 1);
                Debug.Log("[SceneSwitcher] Scene switch triggered by: " + entry.referencePoint.name + " -> Scene " + entry.targetScene);

                // NEW: Loading Overlay anzeigen, falls vorhanden
                if (LoadingOverlayController.Instance != null)
                    LoadingOverlayController.Instance.Show(loadingMessage);

                StartCoroutine(LoadSceneWithDelay(sceneIndex));
                isLoading = true;
                break; // Stop checking other points once one is triggered
            }
        }
    }

    IEnumerator LoadSceneWithDelay(int sceneIndex)
    {
        yield return new WaitForSeconds(1f);

        // Optional: async, damit der Overlay-Text auch wirklich sichtbar bleibt
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneIndex);
        Debug.Log("[SceneSwitcher] Scene Loading: " + sceneIndex);

        // OverlayController blendet beim sceneLoaded selbst aus.
        // Falls du es manuell willst: while (!op.isDone) yield return null;
        yield return op;
    }
}

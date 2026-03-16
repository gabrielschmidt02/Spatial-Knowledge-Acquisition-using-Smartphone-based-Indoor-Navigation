using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneResetManager : MonoBehaviour
{
    public GameObject[] locationPoints;
    public Toggle[] toggleObjects;
    public Button[] locationButton;

    private LocationEnabler navController; // Reference to your script controlling navigation

    void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        navController = FindObjectOfType<LocationEnabler>(); // Replace with your actual script name
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (navController != null)
        {
            ResetNavigationState();
        }
    }

    void ResetNavigationState()
    {
        navController.counter = 0;
        navController.backCounter = 0;

        // Reset toggles
        foreach (Toggle toggle in toggleObjects)
        {
            if (toggle != null)
            {
                toggle.isOn = false;
                toggle.interactable = true;
                toggle.gameObject.SetActive(false);
            }
        }

        // Reset buttons
        foreach (Button button in locationButton)
        {
            if (button != null)
            {
                button.interactable = false;
            }
        }

        // Enable only the first location button
        if (locationButton.Length > 0)
        {
            locationButton[0].interactable = true;
        }

        // Reset immediate location point
        if (navController.locationPoints.Length > 0)
        {
            navController.immediateLocationPoint = navController.locationPoints[0];
        }
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
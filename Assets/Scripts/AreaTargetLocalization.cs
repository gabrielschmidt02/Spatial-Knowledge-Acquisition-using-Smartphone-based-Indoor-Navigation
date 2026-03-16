using UnityEngine;
using Vuforia;

public class AreaTargetLocalization : MonoBehaviour
{
    public ObserverBehaviour[] areaTargets; // List of Area Targets in the scene
    private string currentLocalizedTarget = null; // Name of the current localized target

    void Update()
    {
        foreach (var target in areaTargets)
        {
            
            // Check if the target is currently tracked
            if (target.TargetStatus.Status == Status.TRACKED || target.TargetStatus.Status == Status.EXTENDED_TRACKED)
            {
                
                if (currentLocalizedTarget != target.TargetName)
                {
                    Debug.Log(target);
                    currentLocalizedTarget = target.TargetName;
                    Debug.Log($"User localized in Area Target: {currentLocalizedTarget}");
                }
                return; // Exit once we find the active target
            }
        }

        // If no target is tracked, reset currentLocalizedTarget
        if (currentLocalizedTarget != null)
        {
            Debug.Log("User is not localized in any Area Target.");
            currentLocalizedTarget = null;
        }
    }
}
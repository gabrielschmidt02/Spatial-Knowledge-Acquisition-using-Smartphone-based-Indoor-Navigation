using UnityEngine;
using Vuforia;
public class ConditionalAreaTargetManager : MonoBehaviour
{
    [Header("Group 1: Area Targets 1–7")]
    [SerializeField] private GameObject[] group1Targets; // Area Targets 1–7

    [Header("Group 2: Area Targets 8–9")]
    [SerializeField] private GameObject[] group2Targets; // Area Targets 8 and 9

    private bool group1PoseObserved = false;
    private bool group2PoseObserved = false;

    void Update()
    {
        // Check for pose observed in each group
        group1PoseObserved = IsAnyPoseObserved(group1Targets);
        group2PoseObserved = IsAnyPoseObserved(group2Targets);

        Debug.Log($"Group 1 Pose Observed: {group1PoseObserved}, Group 2 Pose Observed: {group2PoseObserved}");

        // Determine which group to activate/deactivate
        if (group1PoseObserved)
        {
            Debug.Log("Activating Group 1 and Deactivating Group 2");
            ActivateGroup(group1Targets, true);
            ActivateGroup(group2Targets, false);
        }
        else if (group2PoseObserved)
        {
            Debug.Log("Activating Group 2 and Deactivating Group 1");
            ActivateGroup(group1Targets, false);
            ActivateGroup(group2Targets, true);
        }
        else
        {
            Debug.Log("No pose observed in either group. Deactivating all targets.");
            DeactivateAllTargets();
        }
    }

    /// <summary>
    /// Checks if any target in the given group has its pose observed.
    /// </summary>
    /// <param name="targets">Array of Area Target GameObjects.</param>
    /// <returns>True if any target has its pose observed, false otherwise.</returns>
    private bool IsAnyPoseObserved(GameObject[] targets)
    {
        foreach (var target in targets)
        {
            var observerBehaviour = target.GetComponent<ObserverBehaviour>();
            if (observerBehaviour != null &&
                observerBehaviour.TargetStatus.StatusInfo == StatusInfo.NORMAL)
            {
                Debug.Log($"Pose observed for Target: {target.name}");
                return true; // Pose is observed
            }
        }
        return false;
    }

    /// <summary>
    /// Activates or deactivates all targets in the given group.
    /// </summary>
    /// <param name="targets">Array of Area Target GameObjects.</param>
    /// <param name="isActive">True to activate, false to deactivate.</param>
    private void ActivateGroup(GameObject[] targets, bool isActive)
    {
        foreach (var target in targets)
        {
            var observerBehaviour = target.GetComponent<ObserverBehaviour>();
            if (observerBehaviour != null)
            {
                observerBehaviour.enabled = isActive;
                target.SetActive(isActive);
                Debug.Log($"Setting Target: {target.name} to {(isActive ? "Active" : "Inactive")}");
            }
            else
            {
                Debug.LogWarning($"Target {target.name} does not have an ObserverBehaviour component.");
            }
        }
    }

    /// <summary>
    /// Deactivates all targets in both groups.
    /// </summary>
    private void DeactivateAllTargets()
    {
        Debug.Log("Deactivating all targets in Group 1 and Group 2.");
        ActivateGroup(group1Targets, false);
        ActivateGroup(group2Targets, false);
    }
}
using System.Collections.Generic;
using UnityEngine;
using Vuforia;

public class AreaTargetManager : MonoBehaviour
{
    // List of Area Targets to manage
    [SerializeField]
    private List<GameObject> areaTargets;

    // Activation logic variables (e.g., user proximity)
    [SerializeField]
    private Transform userTransform; // User's position (e.g., AR camera)
    [SerializeField]
    private float activationDistance = 5f; // Distance to activate targets

    void Start()
    {
        // Deactivate all Area Targets initially
        foreach (GameObject target in areaTargets)
        {
            SetAreaTargetActive(target, false);
        }
    }

    void Update()
    {
        foreach (GameObject target in areaTargets)
        {
            float distanceToTarget = Vector3.Distance(userTransform.position, target.transform.position);

            Debug.Log($"Target: {target.name}, Distance: {distanceToTarget}, Activation Distance: {activationDistance}");

            if (distanceToTarget <= activationDistance)
            {
                Debug.Log($"Activating {target.name}");
                SetAreaTargetActive(target, true);
            }
            else
            {
                Debug.Log($"Deactivating {target.name}");
                SetAreaTargetActive(target, false);
            }
        }
    }

    /// <summary>
    /// Activates or deactivates an Area Target GameObject.
    /// </summary>
    /// <param name="target">The Area Target GameObject.</param>
    /// <param name="isActive">True to activate, false to deactivate.</param>
    private void SetAreaTargetActive(GameObject target, bool isActive)
    {
        var areaTargetBehaviour = target.GetComponent<AreaTargetBehaviour>();

        if (areaTargetBehaviour != null)
        {
            areaTargetBehaviour.enabled = isActive;
            target.SetActive(isActive);
        }
        else
        {
            Debug.LogWarning($"GameObject {target.name} does not have an AreaTargetBehaviour component.");
        }
    }
}
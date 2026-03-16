using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LocationEnabler : MonoBehaviour
{
    public GameObject[] locationPoints;
    public GameObject ARCam;
    public Toggle[] toggleObjects;
    public Button[] locationButton;
    public float deviationThreshold = 1.0f;
    public GameObject immediateLocationPoint;
    public int counter;
    public int backCounter;
    // Start is called before the first frame update
    private void Awake()
    {
        counter = 0;
        backCounter = 0;
    }

    void Start()
    {

    immediateLocationPoint = locationPoints[counter];
    }

    // Update is called once per frame
    void Update()
    {
            if (immediateLocationPoint != null && ARCam != null)
            {
                float distance = Vector3.Distance(immediateLocationPoint.transform.position, ARCam.transform.position);
                

                if (distance <= deviationThreshold)
                {
                    toggleObjects[counter].gameObject.SetActive(true);
                toggleObjects[counter].isOn = true;
                toggleObjects[counter].interactable = false;
                locationButton[counter].interactable = false;

            }


            }

        if (toggleObjects[counter].isOn)
        {
            counter++;
            locationButton[counter].interactable=true;
            immediateLocationPoint = locationPoints[counter];
            //backCounter = counter - 1;
            //locationButton[backCounter].interactable = false;
            //toggleObjects[backCounter].interactable = false;
        }
     }
    
}

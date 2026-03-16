using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public class SwitchingScenesDistanceThresholdZone2 : MonoBehaviour
{
    public GameObject referencePointZone1;
    public GameObject referencePointZone3;
    public GameObject ARCam;
    public GameObject PanelZone1;
    public GameObject PanelZone3;
    public GameObject Locations;
   
    public Button YesZone1;
    public Button YesZone3;

    public LineRenderer lineRenderer;


    private float lineLength;
    private float newLineLength;
    private float difference;
    public float deviationThreshold = 1.0f;

    // Start is called before the first frame update
    void Start()
    {
        lineLength = newLineLength;

        YesZone1.onClick.AddListener(onClickYesZone1);
        YesZone3.onClick.AddListener(onClickYesZone3);


    }

    // Update is called once per frame
    void Update()
    {
        if (referencePointZone1 != null && ARCam != null)
        {
            float distance = Vector3.Distance(referencePointZone1.transform.position, ARCam.transform.position);
            if (distance <= deviationThreshold)
            {
                PanelZone1.gameObject.SetActive(true);
                Locations.gameObject.SetActive(false);

            }
            else
            {
                PanelZone1.gameObject.SetActive(false);
                Locations.gameObject.SetActive(true);
            }
        }

        if (referencePointZone3 != null && ARCam != null)
        {
            float distance = Vector3.Distance(referencePointZone3.transform.position, ARCam.transform.position);
            if (distance <= deviationThreshold)
            {
                PanelZone3.gameObject.SetActive(true);
                Locations.gameObject.SetActive(false);

            }
            else
            {
                PanelZone3.gameObject.SetActive(false);
                Locations.gameObject.SetActive(true);
            }
        }

    }

    public void onClickYesZone1()
    {
        SceneManager.LoadScene("StudyFirstScene");
    }

    public void onClickYesZone3()
    {
        SceneManager.LoadScene("StudyThirdScene");
    }

}

  

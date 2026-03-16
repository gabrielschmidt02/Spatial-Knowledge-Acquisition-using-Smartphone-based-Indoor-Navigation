using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public class SwitchingScenesDistanceThresholdZone3 : MonoBehaviour
{
    public GameObject referencePointZone2;
    public GameObject referencePointZone4;
    public GameObject ARCam;
    public GameObject PanelZone2;
    public GameObject PanelZone4;
    public GameObject Locations;

    public Button YesZone2;
    public Button YesZone4;

    public LineRenderer lineRenderer;


    private float lineLength;
    private float newLineLength;
    private float difference;
    public float deviationThreshold = 1.0f;

    // Start is called before the first frame update
    void Start()
    {
        lineLength = newLineLength;

        YesZone2.onClick.AddListener(onClickYesZone2);
        YesZone4.onClick.AddListener(onClickYesZone4);
        Locations.SetActive(true);


    }

    // Update is called once per frame
    void Update()
    {
        if (referencePointZone2 != null && ARCam != null)
        {
            float distance = Vector3.Distance(referencePointZone2.transform.position, ARCam.transform.position);
            if (distance <= deviationThreshold)
            {
                PanelZone2.gameObject.SetActive(true);
                Locations.gameObject.SetActive(false);

            }
            else
            {
                PanelZone2.gameObject.SetActive(false);
                Locations.gameObject.SetActive(true);
            }
        }

        if (referencePointZone4 != null && ARCam != null)
        {
            float distance = Vector3.Distance(referencePointZone4.transform.position, ARCam.transform.position);
            if (distance <= deviationThreshold)
            {
                PanelZone4.gameObject.SetActive(true);
                Locations.gameObject.SetActive(false);

            }
            else
            {
                PanelZone4.gameObject.SetActive(false);
                Locations.gameObject.SetActive(true);
            }
        }
    }

    public void onClickYesZone2()
    {
        SceneManager.LoadScene("StudySecondScene");
    }

    public void onClickYesZone4()
    {
        SceneManager.LoadScene("StudyFourthScene");
    }
}

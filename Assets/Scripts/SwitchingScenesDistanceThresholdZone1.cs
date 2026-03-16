using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public class SwitchingScenesDistanceThresholdZone1 : MonoBehaviour
{
    public GameObject referencePoint;
    public GameObject ARCam;
    public GameObject Panel;
    public GameObject Locations;
    public Button Yes;
   
    public LineRenderer lineRenderer;


    private float lineLength;
    private float newLineLength;
    private float difference;
    public float deviationThreshold = 1.0f;

    // Start is called before the first frame update
    void Start()
    {
        lineLength = newLineLength;
        
        Yes.onClick.AddListener(onClickYes);
        

    }

    // Update is called once per frame
    void Update()
    {
        if(referencePoint!=null && ARCam != null)
        {
            float distance = Vector3.Distance(referencePoint.transform.position, ARCam.transform.position);
            if (distance <= deviationThreshold)
            {
                Panel.gameObject.SetActive(true);
                Locations.gameObject.SetActive(false);
                Debug.Log("Panel Active");
            }
            else
            {
                Panel.gameObject.SetActive(false);
                Locations.gameObject.SetActive(true);
            }
        }

    }

    public void onClickYes()
    {
        SceneManager.LoadScene("StudySecondScene");
    }

   
}

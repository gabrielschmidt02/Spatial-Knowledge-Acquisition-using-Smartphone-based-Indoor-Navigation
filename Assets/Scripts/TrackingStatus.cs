using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Vuforia;
using UnityEngine.UI;
using TMPro;
public class TrackingStatus : DefaultAreaTargetEventHandler
{
    
    public PoseReset pose;
    public GameObject instructionPanel;
    private GameObject[] arrowsInScene;

    //public Button navigationMain;
    //public RawImage taskMain;
    //public TextMeshProUGUI distanceBanner;
    public Button[] buttons;
    public bool isTracking;
    public LineRenderer line;

    public GameObject Model;
    

    public void Update()
    {
        
    }

    protected override void OnTrackingLost()
    {
        for(int i=0; i < buttons.Length; i++)
        {
            buttons[i].gameObject.SetActive(false);
        }
        
        pose.ResetPose();
        instructionPanel.gameObject.SetActive(true);
        isTracking = false;

        if(Model != null)
        {
            Model.gameObject.SetActive(true);
        }

        //Debug.Log("Tracking Lost");

        GameObject[] arrows = GameObject.FindGameObjectsWithTag("Arrow");
        arrowsInScene = arrows;
        //foreach (GameObject obj in arrows)
        //{
        //    Destroy(obj.gameObject);
        //}

        line.enabled = false;
      
        //AreaTargetGroup1.SetActive(true);
        //AreaTargetGroup2.SetActive(true);
        //distanceBanner.gameObject.SetActive(false);
        

    }


    protected override void OnTrackingFound()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].gameObject.SetActive(true);
        }
        
        instructionPanel.gameObject.SetActive(false);
        isTracking = true;
        
        foreach (GameObject obj in arrowsInScene)
        {
            obj.gameObject.SetActive(true);
        }
        line.enabled = true;
        if (Model != null)
        {
            Model.gameObject.SetActive(false);
        }

      

        //Debug.Log("Tracking Found");
    }

}

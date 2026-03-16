using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ImageTargets : DefaultObserverEventHandler
{

    public GameObject Map1;
    public GameObject Map2;
    public LineRenderer line;
    public GameObject panel;
    

    protected override void OnTrackingFound()
    {
        Map1.SetActive(true);
        Map2.SetActive(false);
        panel.SetActive(false);
        //line.enabled = false;
    
    }

    protected override void OnTrackingLost()
    {
        //line.enabled = true;
    }

   
}

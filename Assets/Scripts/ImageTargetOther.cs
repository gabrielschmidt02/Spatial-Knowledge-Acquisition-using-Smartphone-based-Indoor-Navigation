using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ImageTargetOther : DefaultObserverEventHandler
{
    public GameObject Map1;
    public GameObject Map2;
    public GameObject panel;
    //public LineRenderer line;
    protected override void OnTrackingFound()
    {
        Map1.SetActive(false);
        Map2.SetActive(true);
        panel.SetActive(false);

        //line.enabled = false;
        
    }

    protected override void OnTrackingLost()
    {
        //line.enabled = true;
    }

}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Vuforia;

public class ToggleAreaTargets : MonoBehaviour
{
    
    private int ZoneHCI;
    private int ZoneSikora;
    private int ZoneAll;

    public bool isInZone1;
    public bool isInZone2;
    public bool isInZone3;

    private int counter;

    public AreaTargetBehaviour[] areaTargetGroup1;
    public AreaTargetBehaviour[] areaTargetGroup2;
    public TrackingStatus[] trackables;

    public GameObject panel;

    public Button Location1;
    public Button Location2;
    public Button Location3;



    // Start is called before the first frame update
    void Start()
    {
        ZoneHCI = LayerMask.NameToLayer("ZoneHCI");
        ZoneSikora = LayerMask.NameToLayer("ZoneSikora");
        ZoneAll = LayerMask.NameToLayer("ZoneAll");
        
   
    }

    // Update is called once per frame
    void Update()
    {
        for(int i=0; i < trackables.Length; i++)
        {
            if (trackables[i].isTracking == true)
            {
                counter++;
            }
        }

        if (counter != 0)
        {
            panel.gameObject.SetActive(false);
        }

    }

    void ActivateGroup1()
    {

        //AreaTargetGroup1.gameObject.SetActive(true);
        //AreaTargetGroup2.gameObject.SetActive(false);
        for(int i=0; i < areaTargetGroup1.Length; i++)
        {
            areaTargetGroup1[i].enabled = true;
        }

        for (int i = 0; i < areaTargetGroup2.Length; i++)
        {
            areaTargetGroup2[i].enabled = false;
        }


        Location1.interactable=true;
        Location2.interactable = true;
        Location3.interactable = false;
    }

    void ActivateGroup2()
    {
        //AreaTargetGroup1.gameObject.SetActive(false);
        //AreaTargetGroup2.gameObject.SetActive(true);

        for (int i = 0; i < areaTargetGroup1.Length; i++)
        {
            areaTargetGroup1[i].enabled = false;
        }

        for (int i = 0; i < areaTargetGroup2.Length; i++)
        {
            areaTargetGroup2[i].enabled = true;
        }

        Location1.interactable = false;
        Location2.interactable = false;
        Location3.interactable = true;
    }

    void ActivateAll()
    {
        for (int i = 0; i < areaTargetGroup1.Length; i++)
        {
            areaTargetGroup1[i].enabled = true;
        }

        for (int i = 0; i < areaTargetGroup2.Length; i++)
        {
            areaTargetGroup2[i].enabled = true;
        }

        Location1.interactable = true;
        Location2.interactable = true;
        Location3.interactable = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == ZoneHCI)
        {
            isInZone1 = true;
            isInZone2 = false;
            isInZone3 = false;
            //ActivateGroup1();
            //Debug.Log("Entered Trigger Zone 1");
        }
        else if (other.gameObject.layer == ZoneSikora)
        {
            isInZone1 = false;
            isInZone2 = true;
            isInZone3 = false;
            //ActivateGroup2();
            //Debug.Log("Entered Trigger Zone 2");
        }

        else if (other.gameObject.layer == ZoneAll)
        {
            isInZone1 = false;
            isInZone2 = false;
            isInZone3 = true;
        }

        


    }

    void OnTriggerStay(Collider other)
    {
        if (other.gameObject.layer == ZoneHCI && isInZone1)
        {
            //Debug.Log("Persistently in Trigger Zone 1");
            ActivateGroup1();
        }
        else if (other.gameObject.layer == ZoneSikora && isInZone2)
        {
            //Debug.Log("Persistently in Trigger Zone 2");
            ActivateGroup2();
        }

        else if (other.gameObject.layer == ZoneAll && isInZone3)
        {
            //Debug.Log("Persistently in Trigger Zone 2");
            ActivateAll();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer == ZoneHCI)
        {
            isInZone1 = false;
            
        }
        else if (other.gameObject.layer == ZoneSikora)
        {
            isInZone2 = false;
            
        }

        else if (other.gameObject.layer == ZoneAll)
        {
            isInZone3 = false;

        }
    }


}

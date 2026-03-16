using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
public class ZoneActivationWithinWIM : MonoBehaviour
{
   public List<GameObject> ARPositions;
   public List<GameObject> WIMPanels;
   public GameObject VRGameObject;
   private int Zone;
   public int activeZoneIndex = -1;
 

    void Start()
    {
        Zone = LayerMask.NameToLayer("Zone");
        for(int i=0; i < WIMPanels.Count; i++)
        {
            WIMPanels[i].SetActive(false); 
        }
        
    }

    void Update()
    {
        UpdateActiveZone();




    }

     private void OnTriggerEnter(Collider collision)
    {
        
            // Check if the collision is with a child object B
            if (collision.gameObject.layer == Zone)
            {
              for (int i = 0; i < ARPositions.Count; i++)
              { 
               if (collision.gameObject.name == ARPositions[i].name)
                {

                    //WIMPanels[i].gameObject.SetActive(true);
                    activeZoneIndex = i; 
                }
               }
            }



    }

    private void UpdateActiveZone()
    {

        for (int i = 0; i < WIMPanels.Count; i++)
        {
            WIMPanels[i].SetActive(i == activeZoneIndex);

        }


    }

}

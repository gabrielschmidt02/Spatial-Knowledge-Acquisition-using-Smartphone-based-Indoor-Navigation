using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroyArrowsZoneActivation : MonoBehaviour
{
    public GameObject Zone1;
    public GameObject Zone2;
    private GameObject[] arrowsZone1;
    private GameObject[] arrowsZone2;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        while (Zone1.activeSelf)
        {
            arrowsZone1 = GameObject.FindGameObjectsWithTag("Arrow");
            foreach (GameObject obj in arrowsZone2)
            {
                Destroy(obj);
            }
        }

        while (Zone2.activeSelf)
        {
            GameObject[] arrowsZone2 = GameObject.FindGameObjectsWithTag("Arrow");
            foreach (GameObject obj in arrowsZone1)
            {
                Destroy(obj);
            }
        }

    }
}

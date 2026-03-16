using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using TMPro;
public class PathfindingHCIFloor : MonoBehaviour
{

    public NavMeshAgent agent;
    public LineRenderer lineRenderer;
    public Transform startPoint;
    Transform endPoint;
    NavMeshPath path;
    public Button pointOfInterest1;
    public Button pointOfInterest2;
    public Button pointOfInterest3;
    public Button pointOfInterest4;
    public Button pointOfInterest5;
    public Button pointOfInterest6;
    public Button pointOfInterest7;
    public Button pointOfInterest8;
    public Transform location1;
    public Transform location2;
    public Transform location3;
    public Transform location4;
    public Transform location5;
    public Transform location6;
    public Transform location7;
    public Transform location8;
    public bool isPoi1;
    public bool isPoi2;
    public bool isPoi3;
    public bool isPoi4;
    public bool isPoi5;
    public bool isPoi6;
    public bool isPoi7;
    public bool isPoi8;
    public bool isClosed;
    public string currentLocation;
    float elapsed;
    //public DistancetoDestination distance_to_destination;
    // Start is called before the first frame update
    void Start()
    {
        lineRenderer.positionCount = 0;
        lineRenderer.startWidth = 0.1f;
        lineRenderer.endWidth = 0.1f;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = Color.red;
        lineRenderer.endColor = Color.red;
        lineRenderer.enabled = true;
        path = new NavMeshPath();


        pointOfInterest1.onClick.AddListener(OnClickPointofInterest1);
        pointOfInterest2.onClick.AddListener(OnClickPointofInterest2);
        pointOfInterest3.onClick.AddListener(OnClickPointofInterest3);
        pointOfInterest4.onClick.AddListener(OnClickPointofInterest4);
        pointOfInterest5.onClick.AddListener(OnClickPointofInterest5);
        pointOfInterest6.onClick.AddListener(OnClickPointofInterest6);
        pointOfInterest7.onClick.AddListener(OnClickPointofInterest7);
        pointOfInterest8.onClick.AddListener(OnClickPointofInterest8);
    }

    // Update is called once per frame
    void Update()
    {
        NavMeshPath path = new NavMeshPath();

        if (isPoi1)
        {

            if (NavMesh.CalculatePath(startPoint.position, location1.position, NavMesh.AllAreas, path))
            {
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }

        }
        if (isPoi2)
        {
            if (NavMesh.CalculatePath(startPoint.position, location2.position, NavMesh.AllAreas, path))
            {
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }
        }

        if (isPoi3)
        {
            if (NavMesh.CalculatePath(startPoint.position, location3.position, NavMesh.AllAreas, path))
            {
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }
        }

        if (isPoi4)
        {
            if (NavMesh.CalculatePath(startPoint.position, location4.position, NavMesh.AllAreas, path))
            {
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }
        }

        if (isPoi5)
        {
            if (NavMesh.CalculatePath(startPoint.position, location5.position, NavMesh.AllAreas, path))
            {
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }
        }

        if (isPoi6)
        {
            if (NavMesh.CalculatePath(startPoint.position, location6.position, NavMesh.AllAreas, path))
            {
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }
        }

        if (isPoi7)
        {
            if (NavMesh.CalculatePath(startPoint.position, location7.position, NavMesh.AllAreas, path))
            {
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }
        }

        if (isPoi8)
        {
            if (NavMesh.CalculatePath(startPoint.position, location8.position, NavMesh.AllAreas, path))
            {
                lineRenderer.positionCount = path.corners.Length;
                for (int i = 0; i < path.corners.Length; i++)
                {
                    lineRenderer.SetPosition(i, path.corners[i]);
                }
            }
        }

    }



    public void OnClickPointofInterest1()
    {
        isPoi1 = true;
        isPoi2 = false;
        isPoi3 = false;
        isPoi4 = false;
        isPoi5 = false;
        isPoi6=false;
        isPoi7=false;
        isPoi8=false;
    isClosed = false;
        currentLocation = pointOfInterest1.GetComponentInChildren<TextMeshProUGUI>().text;
        //distance_to_destination.count = 0;

    }
    public void OnClickPointofInterest2()
    {
        isPoi1 = false;
        isPoi2 = true;
        isPoi3 = false;
        isPoi4 = false;
        isPoi5 = false;
        isPoi6 = false;
        isPoi7 = false;
        isPoi8 = false;
        isClosed = false;

        currentLocation = pointOfInterest2.GetComponentInChildren<TextMeshProUGUI>().text;
        //distance_to_destination.count = 0;
    }
    public void OnClickPointofInterest3()
    {
        isPoi1 = false;
        isPoi2 = false;
        isPoi3 = true;
        isPoi4 = false;
        isPoi5 = false;
        isPoi6 = false;
        isPoi7 = false;
        isPoi8 = false;
        isClosed = false;

        currentLocation = pointOfInterest3.GetComponentInChildren<TextMeshProUGUI>().text;
        //distance_to_destination.count = 0;
    }

    public void OnClickPointofInterest4()
    {
        isPoi1 = false;
        isPoi2 = false;
        isPoi3 = false;
        isPoi4 = true;
        isPoi5 = false;
        isPoi6 = false;
        isPoi7 = false;
        isPoi8 = false;
        isClosed = false;

        currentLocation = pointOfInterest3.GetComponentInChildren<TextMeshProUGUI>().text;
        //distance_to_destination.count = 0;
    }

    public void OnClickPointofInterest5()
    {
        isPoi1 = false;
        isPoi2 = false;
        isPoi3 = false;
        isPoi4 = false;
        isPoi5 = true;
        isPoi6 = false;
        isPoi7 = false;
        isPoi8 = false;
        isClosed = false;
        
        currentLocation = pointOfInterest3.GetComponentInChildren<TextMeshProUGUI>().text;
        //distance_to_destination.count = 0;
    }

    public void OnClickPointofInterest6()
    {
        isPoi1 = false;
        isPoi2 = false;
        isPoi3 = false;
        isPoi4 = false;
        isPoi5 = false;
        isPoi6 = true;
        isPoi7 = false;
        isPoi8 = false;
        isClosed = false;

        currentLocation = pointOfInterest3.GetComponentInChildren<TextMeshProUGUI>().text;
        //distance_to_destination.count = 0;
    }


    public void OnClickPointofInterest7()
    {
        isPoi1 = false;
        isPoi2 = false;
        isPoi3 = false;
        isPoi4 = false;
        isPoi5 = false;
        isPoi6 = false;
        isPoi7 = true;
        isPoi8 = false;
        isClosed = false;

        currentLocation = pointOfInterest3.GetComponentInChildren<TextMeshProUGUI>().text;
        //distance_to_destination.count = 0;
    }


    public void OnClickPointofInterest8()
    {
        isPoi1 = false;
        isPoi2 = false;
        isPoi3 = false;
        isPoi4 = false;
        isPoi5 = false;
        isPoi6 = false;
        isPoi7 = false;
        isPoi8 = true;
        isClosed = false;

        currentLocation = pointOfInterest3.GetComponentInChildren<TextMeshProUGUI>().text;
        //distance_to_destination.count = 0;
    }


}

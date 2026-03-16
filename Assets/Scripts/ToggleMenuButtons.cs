using UnityEngine;
using UnityEngine.UI;

public class ToggleMenuButtons : MonoBehaviour
{
    // Reference to the buttons you want to toggle
    public Button button1;
    public Button button2;
    public Button button3;

    public void Start()
    {
        button1.gameObject.SetActive(false);
        button2.gameObject.SetActive(false);
        button3.gameObject.SetActive(false);
    }


    // This method will be called when the menu button is clicked
    public void OnMenuButtonClick()
    {
        // Toggle the active state of the buttons
        bool areButtonsActive = button1.gameObject.activeSelf;

        button1.gameObject.SetActive(!areButtonsActive);
        button2.gameObject.SetActive(!areButtonsActive);
        button3.gameObject.SetActive(!areButtonsActive);
    }
}
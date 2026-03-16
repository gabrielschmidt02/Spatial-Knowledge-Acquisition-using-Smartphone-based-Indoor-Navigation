using UnityEngine;
using UnityEngine.UI;

public class PersonSelectionUI : MonoBehaviour
{
    public CounterBalancingManager cbManager; // Muss im Inspector gesetzt werden

    private GameObject panel;
    private Button[] buttons;
    private Canvas canvas;

    private void Start()
    {
        // Canvas ist das GameObject, auf dem das Script liegt
        canvas = this.GetComponent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[UI] Dieses Script muss auf einem Canvas liegen!");
            return;
        }

        DebugLog("[UI] Canvas gefunden, erstelle Buttons...");
        CreatePanelWithButtons();
    }

    private void CreatePanelWithButtons()
    {
        // 1. Panel erstellen
        panel = new GameObject("PersonSelectionPanel");
        panel.transform.SetParent(canvas.transform, false);
        RectTransform panelRT = panel.AddComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.5f, 0.5f);
        panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.sizeDelta = new Vector2(600, 200);
        panelRT.anchoredPosition = Vector2.zero;

        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.6f);

        GridLayoutGroup grid = panel.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(200, 100);
        grid.spacing = new Vector2(10, 10);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.MiddleCenter;

        // 2. Buttons erstellen
        buttons = new Button[10];
        for (int i = 0; i < 10; i++)
        {
            int personIndex = i;

            GameObject buttonObj = new GameObject("ButtonPerson" + (i + 1));
            buttonObj.transform.SetParent(panel.transform, false);

            Button button = buttonObj.AddComponent<Button>();
            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = Color.white;

            // Text erzeugen
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(buttonObj.transform, false);

            Text txt = textObj.AddComponent<Text>();
            txt.text = "Person " + (i + 1);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.black;

            // Built-in Font
            Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defaultFont != null)
                txt.font = defaultFont;

            RectTransform txtRT = textObj.GetComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = Vector2.zero;
            txtRT.offsetMax = Vector2.zero;

            // Click Event
            button.onClick.AddListener(() =>
            {
                DebugLog($"[UI] Button 'Person {personIndex + 1}' geklickt.");
                if (cbManager != null)
                {
                    cbManager.SetPersonID(personIndex);

                    // Überprüfen, ob es korrekt gesetzt wurde
                    if (cbManager.personID == personIndex)
                        DebugLog($"[UI] Erfolgreich: CounterBalancingManager.personID wurde auf {cbManager.personID} gesetzt.");
                    else
                        DebugLogWarning($"[UI] Fehler: CounterBalancingManager.personID ist {cbManager.personID}, sollte aber {personIndex} sein!");
                }
                else
                {
                    DebugLogWarning("[UI] Fehler: cbManager ist nicht gesetzt!");
                }

                panel.SetActive(false); // Panel ausblenden
            });

            buttons[i] = button;
        }

        DebugLog("[UI] Buttons erstellt und Panel aktiv.");
    }

    private void DebugLog(string message)
    {
        Debug.Log(message);
    }

    private void DebugLogWarning(string message)
    {
        Debug.LogWarning(message);
    }
}

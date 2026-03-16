using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CounterBalancingManager : MonoBehaviour
{
    public static CounterBalancingManager Instance;

    [Header("Person / Test Subject ID")]
    public int personID = 0; // 0..n

    [Header("Hardcoded Landmark Names in Standard Order")]
    private string[] landmarkNames = new string[8]
    {
        "ElevatorD", //A
        "WC1", //B
        "WC2", //C
        "ElevatorA",
        "ElevatorC",
        "WC3",
        "WC4",
        "ElevatorB"
    };

    private GameObject[] landmarks;

    [Header("Hardcoded Material Names")]
    public string[] baseMaterialNames = new string[8]
    {
        "A_Blue", "B_Olive", "C_Violet", "D_Cyan", "E_Magenta", "F_LightBlue", "G_LightViolet", "H_DarkGreen"
    };
    public string[] fontMaterialNames = new string[8]
    {
        "Blue_Font", "Cyan_Font", "Lilac_Font", "Green_Font", "Magenta_Font", "Mintgreen_Font", "Neongreen_Font", "Navyblue_Font"
    };

    private List<Material> baseMaterials = new List<Material>();
    private List<Material> textMaterials = new List<Material>();

    [Header("Options")]
    [Tooltip("If enabled, the Landmark GameObjects and Renderers will be automatically activated on Play. Disable in production.")]
    public bool activateRenderers = false;

    private enum LandmarkColor { A, B, C, D, E, F, G, H }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LMLog("Singleton set, will not be destroyed on scene load.");

            LoadMaterials();
        }
        else
        {
            LMLog("Duplicate instance found, destroying.");
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
    private void Start() => LMLog("Starting script..");

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        LMLog($"Scene loaded: '{scene.name}'");

        if (baseMaterials.Count == 0 || textMaterials.Count == 0)
            LoadMaterials();

        FindLandmarks();
        ApplyLatinSquareSafe();
    }

    private void LoadMaterials()
    {
        baseMaterials.Clear();
        textMaterials.Clear();

        foreach (string matName in baseMaterialNames)
        {
            Material m = Resources.Load<Material>("Materials/" + matName);
            if (m != null) baseMaterials.Add(m);
            else LMLogWarning("Base material not found: " + matName);
        }

        foreach (string matName in fontMaterialNames)
        {
            Material m = Resources.Load<Material>("Materials/" + matName);
            if (m != null) textMaterials.Add(m);
            else LMLogWarning("Font material not found: " + matName);
        }

        LMLog($"Loaded {baseMaterials.Count} base materials and {textMaterials.Count} font materials.");
    }

    private void FindLandmarks()
    {
        List<GameObject> foundLandmarks = new List<GameObject>();

        for (int i = 0; i < landmarkNames.Length; i++)
        {
            GameObject go = GameObject.Find(landmarkNames[i]);
            if (go != null && go.CompareTag("Landmark"))
            {
                foundLandmarks.Add(go);
                LMLog($"Found landmark in this scene: '{landmarkNames[i]}'");
            }
        }

        landmarks = foundLandmarks.ToArray();
        LMLog($"Total landmarks found in this scene: {landmarks.Length}");
    }

    public void SetPersonID(int newID)
    {
        personID = newID;
        LMLog($"SetPersonID to {personID}");
        ApplyLatinSquareSafe();
    }

    private void ApplyLatinSquareSafe()
    {
        if (landmarks == null || landmarks.Length == 0)
        {
            LMLogWarning("No landmarks found in this scene, skipping ApplyLatinSquare.");
            return;
        }

        if (baseMaterials.Count == 0 || textMaterials.Count == 0)
        {
            LMLogWarning("No materials loaded, skipping ApplyLatinSquare.");
            return;
        }

        ApplyLatinSquare();
    }

    private void ApplyLatinSquare()
    {
        int nLandmarks = landmarks.Length;

        // Generiere die Farbreihenfolge
        List<LandmarkColor> colorOrder = GetColorOrderForPerson(personID);

        for (int i = 0; i < nLandmarks; i++)
        {
            Renderer rend = landmarks[i].GetComponent<Renderer>();
            if (rend == null)
            {
                LMLogWarning($"Landmark '{landmarks[i].name}' has no Renderer component.");
                continue;
            }

            if (activateRenderers)
            {
                if (!landmarks[i].activeSelf) landmarks[i].SetActive(true);
                if (!rend.enabled) rend.enabled = true;
            }

            LandmarkColor colorEnum = colorOrder[i % colorOrder.Count];
            int matIndex = (int)colorEnum;

            Material[] mats = rend.sharedMaterials.Length >= 2 ? rend.sharedMaterials : new Material[2];
            mats[0] = baseMaterials[matIndex];
            mats[1] = textMaterials[matIndex];
            rend.sharedMaterials = mats;

            LMLog($"Applied materials to landmark '{landmarks[i].name}': Base='{baseMaterials[matIndex].name}', Font='{textMaterials[matIndex].name}'");
        }

        LMLog($"Materials assignment complete for personID {personID}, applied to {nLandmarks} landmarks in this scene.");
    }

    private List<LandmarkColor> GetColorOrderForPerson(int pid)
    {
        LandmarkColor[] baseSequence = (LandmarkColor[])Enum.GetValues(typeof(LandmarkColor));

        // Latin square + mirrored sequences für die ersten 16 Teilnehmer
        if (pid < 16)
        {
            List<LandmarkColor> sequence = new List<LandmarkColor>();

            if (pid < 8)
            {
                // Standard Latin Square
                for (int i = 0; i < baseSequence.Length; i++)
                    sequence.Add(baseSequence[(i + pid) % baseSequence.Length]);
            }
            else
            {
                // Mirrored Latin Square
                for (int i = 0; i < baseSequence.Length; i++)
                    sequence.Add(baseSequence[(baseSequence.Length - 1 - i + (pid - 8)) % baseSequence.Length]);
            }

            return sequence;
        }
        else
        {
            // Ab Teilnehmer 17 einfach deterministisch unique Reihenfolge
            List<LandmarkColor> list = new List<LandmarkColor>(baseSequence);
            // Verwende PID als Seed für deterministische, unique Permutation
            System.Random rng = new System.Random(pid);
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                LandmarkColor temp = list[k];
                list[k] = list[n];
                list[n] = temp;
            }
            return list;
        }
    }

    private void LMLog(string msg) => Debug.Log($"[Landmark] {msg}");
    private void LMLogWarning(string msg) => Debug.LogWarning($"[Landmark] {msg}");
    private void LMLogError(string msg) => Debug.LogError($"[Landmark] {msg}");
}

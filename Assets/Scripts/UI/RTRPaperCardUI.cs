
using TMPro;
using System.Collections;
using System;
using UnityEngine;
using UnityEngine.UI;

public class RTRPaperCardUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text headingText;
    [SerializeField] private TMP_Text departureText;
    [SerializeField] private TMP_Text destinationText;
    [SerializeField] private TMP_Text callSignText;
    [SerializeField] private Button startButton;

    private RTRDataSet dataSet;
    private PaperManager paperManager;
    private string localPaperFilePath;
    private Action<string> updatePaperAction;

    public void Populate(
        RTRDataSet selectedDataSet,
        int paperNumber,
        PaperManager manager)
    {
        dataSet = selectedDataSet;
        localPaperFilePath = null;
        paperManager = manager;

        if (dataSet == null)
        {
            Debug.LogError(
                "RTRPaperCardUI: RTRDataSet is null.", this);
            return;
        }

        if (headingText != null)
            headingText.text = $"Paper {paperNumber}";

        AircraftInformationData aircraft =
            dataSet.aircraftInformation;

        if (aircraft != null)
        {
            if (departureText != null)
                departureText.text = aircraft.departure ?? "";

            if (destinationText != null)
                destinationText.text = aircraft.destination ?? "";

            if (callSignText != null)
                callSignText.text = aircraft.callSign ?? "";
        }
        else
        {
            Debug.LogWarning(
                $"RTRPaperCardUI: '{dataSet.name}' has no " +
                "AircraftInformationData.", this);
        }

        Debug.Log(
            $"RTRPaperCardUI: Populated card for paper " +
            $"'{dataSet.name}'.",
            this);
        if (startButton != null)
        {
            Debug.Log(
                $"RTRPaperCardUI: Adding Start button listener for " +
                $"paper '{dataSet.name}'.",
                this);
            startButton.onClick.RemoveListener(OnStartClicked);
            startButton.onClick.AddListener(OnStartClicked);
        }
        else {
        Debug.Log(
                $"RTRPaperCardUI: Start button reference is " +
                $"missing for paper '{dataSet.name}'.",
                this);
        }

            Debug.Log(
                $"RTRPaperCardUI: Start button listener added for " +
                $"paper '{dataSet.name}'.",
                this);
    }

    public void PopulateLocalPaper(
        RTRPaperJson paper,
        string paperFilePath,
        int paperNumber,
        PaperManager manager,
        Action<string> onUpdatePaper)
    {
        dataSet = null;
        localPaperFilePath = paperFilePath;
        paperManager = manager;
        updatePaperAction = onUpdatePaper;

        if (paper == null)
            return;

        if (headingText != null)
            headingText.text = "Paper " + paperNumber + ": " + paper.title;

        if (departureText != null)
            departureText.text = paper.aircraftInformation.departure ?? "";
        if (destinationText != null)
            destinationText.text = paper.aircraftInformation.destination ?? "";
        if (callSignText != null)
            callSignText.text = paper.aircraftInformation.callSign ?? "";

        if (startButton != null)
        {
            startButton.onClick.RemoveListener(OnStartClicked);
            startButton.onClick.AddListener(OnStartClicked);
            AddUpdateButton();
        }
    }

    private void AddUpdateButton()
    {
        int buttonIndex = startButton.transform.GetSiblingIndex();
        GameObject rowObject = new GameObject("Paper Actions", typeof(RectTransform));
        rowObject.transform.SetParent(transform, false);
        rowObject.transform.SetSiblingIndex(buttonIndex);

        HorizontalLayoutGroup rowLayout = rowObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 12f;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        rowObject.AddComponent<LayoutElement>().preferredHeight = 44f;

        startButton.transform.SetParent(rowObject.transform, false);
        SetActionButtonSize(startButton);

        GameObject updateObject = Instantiate(startButton.gameObject, rowObject.transform);
        updateObject.name = "Update Paper Button";
        Button updateButton = updateObject.GetComponent<Button>();
        updateButton.onClick.RemoveAllListeners();
        updateButton.onClick.AddListener(() => updatePaperAction?.Invoke(localPaperFilePath));
        SetActionButtonSize(updateButton);

        TMP_Text label = updateObject.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.text = "Update";

        Graphic graphic = updateButton.targetGraphic;
        if (graphic != null)
            graphic.color = new Color(0.34f, 0.40f, 0.48f, 1f);
    }

    private static void SetActionButtonSize(Button button)
    {
        LayoutElement layout = button.GetComponent<LayoutElement>();
        if (layout == null)
            layout = button.gameObject.AddComponent<LayoutElement>();
        layout.minWidth = 150f;
        layout.preferredWidth = 150f;
        layout.minHeight = 42f;
        layout.preferredHeight = 42f;
    }

    private void OnStartClicked()
    {

        Debug.Log(
            $"RTRPaperCardUI: Start button clicked for " +
            $"paper '{(dataSet != null ? dataSet.name : localPaperFilePath)}'.",
            this);
        if (paperManager == null)
        {

            Debug.Log(
                "RTRPaperCardUI: PaperManager reference is missing.",
                this);
            return;
        }

        if (!string.IsNullOrEmpty(localPaperFilePath))
        {
            if (startButton != null)
                startButton.interactable = false;
            StartCoroutine(LoadLocalPaperAndStart());
            return;
        }

        paperManager.SelectDataSetAndStart(dataSet);
    }

    private IEnumerator LoadLocalPaperAndStart()
    {
        RTRDataSet loadedDataSet = null;
        string error = null;
        yield return RTRRuntimePaperLoader.LoadPaper(
            localPaperFilePath,
            (paper, ownedAssets, loadError) =>
            {
                loadedDataSet = paper;
                error = loadError;
            });

        if (loadedDataSet == null)
        {
            Debug.LogError("Could not load local paper: " + error, this);
            if (startButton != null)
                startButton.interactable = true;
            yield break;
        }

        paperManager.SelectDataSetAndStart(loadedDataSet);
    }

    private void OnDestroy()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(OnStartClicked);
    }
}

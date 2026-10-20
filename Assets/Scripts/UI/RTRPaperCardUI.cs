
using TMPro;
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

    public void Populate(
        RTRDataSet selectedDataSet,
        int paperNumber,
        PaperManager manager)
    {
        dataSet = selectedDataSet;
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

    private void OnStartClicked()
    {

        Debug.Log(
            $"RTRPaperCardUI: Start button clicked for " +
            $"paper '{dataSet.name}'.",
            this);
        if (paperManager == null)
        {

            Debug.Log(
                "RTRPaperCardUI: PaperManager reference is missing.",
                this);
            return;
        }

        paperManager.SelectDataSetAndStart(dataSet);
    }

    private void OnDestroy()
    {
        if (startButton != null)
            startButton.onClick.RemoveListener(OnStartClicked);
    }
}

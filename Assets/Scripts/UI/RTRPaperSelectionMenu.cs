
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RTRPaperSelectionMenu : MonoBehaviour
{
    public enum PaperCmsUiMode
    {
        Canvas,
        UIToolkit
    }

    [Header("Prefab")]
    [SerializeField] private RTRPaperCardUI paperCardPrefab;

    [Header("UI Container")]
    [SerializeField] private Transform contentParent;

    [Header("RTR Paper Datasets")]
    [SerializeField]
    private List<RTRDataSet> dataSets =
        new List<RTRDataSet>();

    [Header("Options")]
    [SerializeField] private bool populateOnStart = true;
    [SerializeField] private bool clearExistingCards = true;


    [SerializeField] private PaperManager paperManager;
    [Header("Paper CMS UI")]
    [SerializeField] private PaperCmsUiMode cmsUiMode = PaperCmsUiMode.Canvas;

    private readonly List<LocalPaperEntry> localPapers =
        new List<LocalPaperEntry>();

    private RTRPaperCmsRuntimeUI legacyCms;
    private RTRPaperCmsUIToolkitUI toolkitCms;


    private void Start()
    {
        ClearAllAnswerResults();

        legacyCms = GetComponent<RTRPaperCmsRuntimeUI>();
        if (legacyCms == null)
            legacyCms = gameObject.AddComponent<RTRPaperCmsRuntimeUI>();

        toolkitCms = GetComponent<RTRPaperCmsUIToolkitUI>();
        if (toolkitCms == null)
            toolkitCms = gameObject.AddComponent<RTRPaperCmsUIToolkitUI>();

        if (cmsUiMode == PaperCmsUiMode.Canvas)
        {
            legacyCms.enabled = true;
            toolkitCms.enabled = false;
            legacyCms.Initialize(this);
        }
        else
        {
            legacyCms.enabled = false;
            toolkitCms.enabled = true;
            toolkitCms.Initialize(this);
        }

        if (populateOnStart)
            StartCoroutine(RefreshPapersRoutine());
    }

    public void RefreshPaperCatalog()
    {
        StartCoroutine(RefreshPapersRoutine());
    }

    private IEnumerator RefreshPapersRoutine()
    {
        localPapers.Clear();
        List<string> errors;
        List<string> paperFiles = RTRPaperFileStore.FindPaperFiles(out errors);
        foreach (string error in errors)
            Debug.LogWarning("RTR paper catalog: " + error, this);

        foreach (string paperFile in paperFiles)
        {
            if (!RTRPaperFileStore.TryRead(
                    paperFile,
                    out RTRPaperJson paper,
                    out string error))
            {
                Debug.LogWarning("Skipping local paper: " + error, this);
                continue;
            }

            localPapers.Add(new LocalPaperEntry
            {
                paper = paper,
                filePath = paperFile
            });
        }

        PopulatePapers();
        yield break;
    }

    private void ClearAllAnswerResults()
    {
        int questionsReset = 0;
        int interactionsReset = 0;

        foreach (RTRDataSet dataSet in dataSets)
        {
            if (dataSet == null || dataSet.phase == null)
                continue;

            foreach (PhaseElement phaseElement in dataSet.phase)
            {
                if (phaseElement == null ||
                    phaseElement.flightPhaseData == null ||
                    phaseElement.flightPhaseData.questions == null)
                {
                    continue;
                }

                foreach (QuestionData question in
                         phaseElement.flightPhaseData.questions)
                {
                    if (question == null)
                        continue;

                    // Clear the main question's result fields.
                    question.studentAnswer = string.Empty;
                    question.isCorrectAnswer = false;
                    question.explanation = string.Empty;
                    
                    questionsReset++;

                    // Clear every interaction belonging to this question.
                    if (question.interactions == null)
                        continue;

                    foreach (RTRInteractionData interaction in
                             question.interactions)
                    {
                        if (interaction == null)
                            continue;

                        interaction.studentAnswer = string.Empty;
                        interaction.isCorrectAnswer = false;
                        interaction.explanation = string.Empty;
                        interaction.hasBeenAttempted = false;

                        interactionsReset++;
                    }
                }
            }
        }

        Debug.Log(
            $"RTRPaperSelectionMenu: Reset results for {questionsReset} " +
            $"questions and {interactionsReset} interactions.",
            this);
    }


    [ContextMenu("Populate Papers")]
    public void PopulatePapers()
    {
        if (paperCardPrefab == null)
        {
            Debug.LogError(
                "RTRPaperSelectionMenu: Paper Card Prefab " +
                "has not been assigned.",
                this);
            return;
        }

        if (contentParent == null)
        {
            Debug.LogError(
                "RTRPaperSelectionMenu: Content Parent " +
                "has not been assigned.",
                this);
            return;
        }

        if (clearExistingCards)
        {
            ClearExistingCards();
        }

        int paperNumber = 1;

        foreach (RTRDataSet dataSet in dataSets)
        {
            if (dataSet == null)
            {
                Debug.LogWarning(
                    "RTRPaperSelectionMenu: A dataset entry " +
                    "is empty. Skipping it.",
                    this);
                continue;
            }

            RTRPaperCardUI card = Instantiate(
                paperCardPrefab,
                contentParent);

            card.Populate(dataSet, paperNumber, paperManager);
            paperNumber++;
        }

        foreach (LocalPaperEntry localPaper in localPapers)
        {
            RTRPaperCardUI card = Instantiate(paperCardPrefab, contentParent);
            System.Action<string> updateAction = cmsUiMode == PaperCmsUiMode.Canvas
                ? (System.Action<string>)legacyCms.OpenForUpdate
                : toolkitCms.OpenForUpdate;
            card.PopulateLocalPaper(
                localPaper.paper,
                localPaper.filePath,
                paperNumber,
                paperManager,
                updateAction);
            paperNumber++;
        }

        Debug.Log(
            $"RTRPaperSelectionMenu: Created " +
            $"{paperNumber - 1} paper cards.",
            this);
    }

    private void ClearExistingCards()
    {
        for (int i = contentParent.childCount - 1; i >= 0; i--)
        {
            Destroy(contentParent.GetChild(i).gameObject);
        }
    }

    private sealed class LocalPaperEntry
    {
        public RTRPaperJson paper;
        public string filePath;
    }
}

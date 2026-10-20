
using System.Collections.Generic;
using UnityEngine;

public class RTRPaperSelectionMenu : MonoBehaviour
{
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


    private void Start()
    {
        ClearAllAnswerResults();

        if (populateOnStart)
        {
            PopulatePapers();
        }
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
}


using TMPro;
using UnityEngine;

public class QuestionResultManager : MonoBehaviour
{
    [Header("Standard Question UI")]
    [SerializeField] private QuestionResultItemUI questionResultPrefab;

    [Header("Interaction Question UI")]
    [SerializeField] private InteractionQuestionResultItemUI interactionQuestionResultPrefab;

    [Header("Result Container")]
    [SerializeField] private Transform questionResultArea;

    [Header("Dataset")]
    [Tooltip("Optional fallback when no dataset was selected through PaperManager.")]
    [SerializeField] private RTRDataSet fallbackDataSet;


    [Header("Test Statistics UI")]
    [SerializeField] private TMP_Text percentageText;
    [SerializeField] private TMP_Text timeTakenText;
    [SerializeField] private TMP_Text mistakesMadeText;

    private RTRDataSet activeDataSet;

    private void Start()
    {
        LoadResults();
    }

    public void LoadResults()
    {
        // Prefer the dataset selected on the paper selection screen.
        if (PaperManager.Instance != null &&
            PaperManager.Instance.SelectedDataSet != null)
        {
            activeDataSet = PaperManager.Instance.SelectedDataSet;
        }
        else
        {
            activeDataSet = fallbackDataSet;
        }

        if (activeDataSet == null)
        {
            Debug.LogError(
                "QuestionResultManager: No RTRDataSet selected " +
                "and no fallback dataset assigned.", this);
            return;
        }

        if (questionResultArea == null)
        {
            Debug.LogError(
                "QuestionResultManager: Question Result Area is not assigned.",
                this);
            return;
        }

        if (activeDataSet.phase == null)
        {
            Debug.LogError(
                "QuestionResultManager: Dataset has no phase list.", this);
            return;
        }

        // Validate the relevant prefabs before clearing existing results.
        bool hasStandardQuestions = false;
        bool hasInteractionQuestions = false;

        foreach (PhaseElement phaseElement in activeDataSet.phase)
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

                if (question.requiresATCInteraction)
                    hasInteractionQuestions = true;
                else
                    hasStandardQuestions = true;
            }
        }

        if (hasStandardQuestions && questionResultPrefab == null)
        {
            Debug.LogError(
                "QuestionResultManager: Standard question result prefab " +
                "is not assigned.", this);
            return;
        }

        if (hasInteractionQuestions &&
            interactionQuestionResultPrefab == null)
        {
            Debug.LogError(
                "QuestionResultManager: Interaction question result prefab " +
                "is not assigned.", this);
            return;
        }

        // Remove previously generated result cards.
        for (int i = questionResultArea.childCount - 1; i >= 0; i--)
        {
            Destroy(questionResultArea.GetChild(i).gameObject);
        }

        int standardCount = 0;
        int interactionCount = 0;

        foreach (PhaseElement phaseElement in activeDataSet.phase)
        {
            if (phaseElement == null ||
                phaseElement.flightPhaseData == null ||
                phaseElement.flightPhaseData.questions == null)
            {
                continue;
            }

            foreach (QuestionData questionData in
                     phaseElement.flightPhaseData.questions)
            {
                if (questionData == null)
                    continue;

                if (questionData.requiresATCInteraction)
                {
                    InteractionQuestionResultItemUI resultItem =
                        Instantiate(
                            interactionQuestionResultPrefab,
                            questionResultArea);

                    resultItem.Populate(questionData);
                    interactionCount++;
                }
                else
                {
                    QuestionResultItemUI resultItem =
                        Instantiate(
                            questionResultPrefab,
                            questionResultArea);

                    resultItem.Populate(questionData);
                    standardCount++;
                }
            }
        }

        Debug.Log(
            $"QuestionResultManager: Created {standardCount} standard " +
            $"result cards and {interactionCount} interaction result cards " +
            $"from dataset '{activeDataSet.name}'.", this);

        DisplayTestStatistics();
    }


    private void DisplayTestStatistics()
    {
        if (PaperManager.Instance == null)
        {
            Debug.LogError(
                "QuestionResultManager: PaperManager.Instance is null.",
                this
            );
            return;
        }

        PaperManager paperManager = PaperManager.Instance;

        // 1. Calculate percentage.
        if (percentageText != null)
        {
            int total = paperManager.TotalAnswerableItems;
            int correct = paperManager.CorrectAnswers;

            float percentage = total > 0
                ? (correct / (float)total) * 100f
                : 0f;

            percentageText.text = $"{percentage:F1}%";
        }

        // 2. Display elapsed time as HH:MM:SS.
        if (timeTakenText != null)
        {
            int totalSeconds = Mathf.Max(
                0,
                Mathf.FloorToInt(paperManager.TimeTakenSeconds)
            );

            int hours = totalSeconds / 3600;
            int minutes = (totalSeconds % 3600) / 60;
            int seconds = totalSeconds % 60;

            timeTakenText.text =
                $"{hours:D2}:{minutes:D2}:{seconds:D2}";
        }

        // 3. Display mistakes made.
        if (mistakesMadeText != null)
        {
            mistakesMadeText.text =
                paperManager.MistakesMade.ToString();
        }

        Debug.Log(
            "QuestionResultManager: Test statistics displayed. " +
            $"Percentage: {percentageText?.text}, " +
            $"Time: {timeTakenText?.text}, " +
            $"Mistakes: {mistakesMadeText?.text}",
            this
        );
    }

}

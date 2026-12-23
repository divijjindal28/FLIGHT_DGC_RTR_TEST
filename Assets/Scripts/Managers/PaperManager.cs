
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PaperManager : MonoBehaviour
{
    public static PaperManager Instance { get; private set; }

    [Header("Selected Paper")]
    [SerializeField] private RTRDataSet selectedDataSet;

    public RTRDataSet SelectedDataSet => selectedDataSet;

    [Header("Scene Settings")]
    [SerializeField] private string testSceneName;
    [SerializeField] private string resultSceneName = "RTR_FINAL_RESULT";

    [Header("Session Statistics")]
    [SerializeField] private int totalAnswerableItems;
    [SerializeField] private int correctAnswers;
    [SerializeField] private int mistakesMade;
    [SerializeField] private float timeTakenSeconds;

    [Header("Session Status")]
    [SerializeField] private bool sessionStarted;
    [SerializeField] private bool sessionFinished;

    [Header("Timer Debug")]
    [SerializeField] private float sessionStartTime;

    public int TotalAnswerableItems => totalAnswerableItems;
    public int CorrectAnswers => correctAnswers;
    public int MistakesMade => mistakesMade;
    public float TimeTakenSeconds => timeTakenSeconds;
    public bool SessionStarted => sessionStarted;
    public bool SessionFinished => sessionFinished;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == resultSceneName)
        {
            FinishSession();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SelectDataSet(RTRDataSet dataSet)
    {
        if (dataSet == null)
        {
            Debug.LogError("PaperManager: Cannot select a null RTRDataSet.");
            return;
        }

        selectedDataSet = dataSet;
        Debug.Log($"PaperManager: Selected paper '{dataSet.name}'.");
    }

    public void SelectDataSetAndStart(RTRDataSet dataSet)
    {
        SelectDataSet(dataSet);

        if (SelectedDataSet == null)
            return;

        if (string.IsNullOrWhiteSpace(testSceneName))
        {
            Debug.LogWarning("PaperManager: No test scene name configured.");
            return;
        }

        StartNewSession();

        if (SessionStarted)
            SceneManager.LoadScene(testSceneName);
    }

    public void StartNewSession()
    {
        if (SelectedDataSet == null)
        {
            Debug.LogError(
                "PaperManager: Cannot start a session without a selected dataset.");
            return;
        }

        ResetAnswerState(SelectedDataSet);
        totalAnswerableItems = CountAnswerableItems(SelectedDataSet);
        correctAnswers = 0;
        mistakesMade = 0;
        timeTakenSeconds = 0f;

        sessionStartTime = Time.realtimeSinceStartup;
        sessionStarted = true;
        sessionFinished = false;

        Debug.Log(
            $"PaperManager: Session started. " +
            $"Answerable items: {TotalAnswerableItems}");
    }

    private void ResetAnswerState(RTRDataSet dataSet)
    {
        if (dataSet == null || dataSet.phase == null)
            return;

        foreach (PhaseElement phaseElement in dataSet.phase)
        {
            if (phaseElement?.flightPhaseData?.questions == null)
                continue;

            foreach (QuestionData question in phaseElement.flightPhaseData.questions)
            {
                if (question == null)
                    continue;

                question.studentAnswer = string.Empty;
                question.explanation = string.Empty;
                question.isCorrectAnswer = false;

                if (question.interactions == null)
                    continue;

                foreach (RTRInteractionData interaction in question.interactions)
                {
                    if (interaction == null)
                        continue;

                    interaction.studentAnswer = string.Empty;
                    interaction.explanation = string.Empty;
                    interaction.isCorrectAnswer = false;
                    interaction.hasBeenAttempted = false;
                }
            }
        }
    }

    private int CountAnswerableItems(RTRDataSet dataSet)
    {
        int count = 0;

        if (dataSet == null || dataSet.phase == null)
            return count;

        foreach (PhaseElement phaseElement in dataSet.phase)
        {
            if (phaseElement == null ||
                phaseElement.flightPhaseData == null ||
                phaseElement.flightPhaseData.questions == null)
                continue;

            foreach (QuestionData question in
                     phaseElement.flightPhaseData.questions)
            {
                if (question == null)
                    continue;

                if (!question.requiresATCInteraction)
                {
                    count++;
                    continue;
                }

                if (question.interactions == null)
                    continue;

                foreach (RTRInteractionData interaction in question.interactions)
                {
                    if (interaction != null)
                        count++;
                }
            }
        }

        return count;
    }

    public void RegisterCorrectAnswer()
    {
        if (!SessionStarted || SessionFinished)
            return;

        correctAnswers = Mathf.Min(
            correctAnswers + 1,
            TotalAnswerableItems);
    }

    public void SetMistakesMade(int mistakes)
    {
        if (!SessionStarted || SessionFinished)
            return;

        mistakesMade = Mathf.Max(0, mistakes);
    }

    public void FinishSession()
    {
        if (!SessionStarted || SessionFinished)
            return;

        timeTakenSeconds = Mathf.Max(
            0f,
            Time.realtimeSinceStartup - sessionStartTime);

        sessionFinished = true;

        Debug.Log(
            $"PaperManager: Session finished.\n" +
            $"Correct: {CorrectAnswers}/{TotalAnswerableItems}\n" +
            $"Mistakes: {MistakesMade}\n" +
            $"Time: {TimeTakenSeconds:F1} seconds");
    }

    public void LoadResultsScene()
    {
        FinishSession();

        if (string.IsNullOrWhiteSpace(resultSceneName))
        {
            Debug.LogError("PaperManager: Result scene name is empty.");
            return;
        }

        SceneManager.LoadScene(resultSceneName);
    }

    private void Update()
    {
        // Keep the displayed elapsed time live during the test.
        if (sessionStarted && !sessionFinished)
        {
            timeTakenSeconds = Mathf.Max(
                0f,
                Time.realtimeSinceStartup - sessionStartTime);
        }
    }
}

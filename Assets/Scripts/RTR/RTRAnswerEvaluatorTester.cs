using System;
using System.Collections;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;



public enum EvaluationMode
{
    Online,
    Local,
    Algorithmic,
    Gemini
}



public class RTRAnswerEvaluatorTester : MonoBehaviour
{
    [Serializable]
    private class GradioRequest
    {
        public string[] data;
    }


    [Serializable]
    private class GradioEventResponse
    {
        public string event_id;
    }


    // --------------------------------------------------
    // References
    // --------------------------------------------------

    [Header("References")]
    [SerializeField] private RTRQuestionNavigator questionNavigator;
    [SerializeField] private TMP_InputField studentAnswerInput;

    [SerializeField] private Button sendButton;

    [SerializeField] private RTRInteractionController interactionController;

    [SerializeField]
    private RTRLocalTTS localTTS;


    // --------------------------------------------------
    // Result UI
    // --------------------------------------------------

    [Header("Result UI")]
    [SerializeField] private TMP_Text reasonText;

    [SerializeField] private TMP_Text correctnessText;

    // --------------------------------------------------
    // Dialogue
    // --------------------------------------------------
    [SerializeField] private GameObject DialogueContainer;
    [SerializeField] private GameObject EvaluationDialogue;

    // --------------------------------------------------
    // Evaluation Mode
    // --------------------------------------------------

    [Header("Evaluation Mode")]
    [SerializeField]
    private EvaluationMode evaluationMode =
        EvaluationMode.Online;

    [Header("Gemini")]
    [Tooltip("Used for local testing. Do not include this key in a build that you distribute.")]
    [SerializeField]
    private string geminiApiKey;

    [SerializeField]
    private string geminiModel = "gemini-3.8-flash";

    [SerializeField, TextArea(10, 30)]
    private string geminiParentPrompt;


    // --------------------------------------------------
    // Hugging Face
    // --------------------------------------------------

    [Header("Hugging Face")]
    [SerializeField]
    private string spaceUrl =
        "https://divij28-dgca-rtr-evaluator.hf.space";

    [Header("Development Token")]
    [SerializeField]
    private string hfToken;


    // --------------------------------------------------
    // Current Question
    // --------------------------------------------------

    private QuestionData currentQuestion;

    private RTRInteractionData currentDisplayedInteraction;
    // --------------------------------------------------
    // Evaluator
    // --------------------------------------------------

    private IAnswerEvaluator answerEvaluator;
    [SerializeField]
    private RTRQuestionStatusTracker questionStatusTracker;


    [SerializeField] private RTRMistakeTracker mistakeTracker;

    [SerializeField]
    private RTRApiCostTracker apiCostTracker;
    // --------------------------------------------------
    // Start
    // --------------------------------------------------



    private void Start()
    {
        SetupEvaluator();

        if (sendButton != null)
            sendButton.onClick.AddListener(SendAnswer);

        RefreshCurrentQuestion();
    }


    // --------------------------------------------------
    // Setup Evaluator
    // --------------------------------------------------

    private void ShowHideEvaluationDialogue(bool isVisible) {
        DialogueContainer.SetActive(isVisible);
        EvaluationDialogue.SetActive(isVisible);
    }

    private void SetupEvaluator()
    {
        switch (evaluationMode)
        {
            case EvaluationMode.Online:

                answerEvaluator =
                    new OnlineAnswerEvaluator(
                        spaceUrl,
                        hfToken,
                        apiCostTracker
                    );

                Debug.Log(
                    "RTR Evaluator Mode: ONLINE"
                );

                break;


            case EvaluationMode.Local:

                answerEvaluator =
                    new LocalAnswerEvaluator();

                Debug.Log(
                    "RTR Evaluator Mode: LOCAL"
                );

                break;


            case EvaluationMode.Algorithmic:

                answerEvaluator = new AlgorithmicAnswerEvaluator();

                Debug.Log(
                    "RTRAnswerEvaluatorTester: " +
                    "Evaluation Mode: ALGORITHMIC RAPIDFUZZ MATCHING"
                );

                break;

            case EvaluationMode.Gemini:

                answerEvaluator = new GeminiAnswerEvaluator(
                    geminiApiKey,
                    geminiModel,
                    geminiParentPrompt);

                Debug.Log("RTR Evaluator Mode: GEMINI REST API");

                break;

        }
    }


    // --------------------------------------------------
    // Update
    // --------------------------------------------------

    private void Update()
    {
        RefreshCurrentQuestion();
        RefreshExpectedAnswerWhenInteractionChanges();

    }


    // --------------------------------------------------
    // Question Refresh
    // --------------------------------------------------

    private void RefreshCurrentQuestion()
    {
        if (questionNavigator == null)
            return;

        QuestionData newQuestion =
            questionNavigator.CurrentQuestion;

        if (newQuestion == null)
            return;

        if (newQuestion == currentQuestion)
            return;

        currentQuestion = newQuestion;

        currentDisplayedInteraction =
            currentQuestion.requiresATCInteraction
                ? questionNavigator.CurrentInteraction
                : null;

        // Refresh the expected answer in the input field.
        RefreshExpectedAnswerInput();

        //// Clear previous result.
        //if (reasonText != null)
        //    reasonText.text = "";

        //if (correctnessText != null)
        //    correctnessText.text = "";
    }

    private void RefreshExpectedAnswerInput()
    {
        if (studentAnswerInput == null ||
            currentQuestion == null)
        {
            return;
        }

        if (currentQuestion.requiresATCInteraction)
        {
            RTRInteractionData interaction =
                questionNavigator != null
                    ? questionNavigator.CurrentInteraction
                    : null;

            studentAnswerInput.text =
                interaction != null
                    ? interaction.expectedAnswer
                    : string.Empty;
        }
        else
        {
            studentAnswerInput.text =
                currentQuestion.answer;
        }

        studentAnswerInput.caretPosition =
            studentAnswerInput.text.Length;
    }


    private void RefreshExpectedAnswerWhenInteractionChanges()
    {
        if (questionNavigator == null ||
            currentQuestion == null ||
            !currentQuestion.requiresATCInteraction)
        {
            return;
        }

        RTRInteractionData interaction =
            questionNavigator.CurrentInteraction;

        if (interaction == currentDisplayedInteraction)
            return;

        currentDisplayedInteraction = interaction;

        RefreshExpectedAnswerInput();
    }


    // --------------------------------------------------
    // Send Answer
    // --------------------------------------------------

    public void SendAnswer()
    {
        if (currentQuestion == null)
        {
            Debug.LogWarning(
                "RTRAnswerEvaluatorTester: No current question."
            );

            return;
        }


        if (studentAnswerInput == null)
        {
            Debug.LogWarning(
                "RTRAnswerEvaluatorTester: " +
                "Student Answer InputField is not assigned."
            );

            return;
        }


        if (answerEvaluator == null)
        {
            Debug.LogWarning(
                "RTRAnswerEvaluatorTester: " +
                "No evaluator has been initialized."
            );

            return;
        }


        StartCoroutine(
            EvaluateCurrentAnswer()
        );
    }


    // --------------------------------------------------
    // Evaluate Current Answer
    // --------------------------------------------------

    private IEnumerator EvaluateCurrentAnswer()
    {
        //if (sendButton != null)
        //    sendButton.interactable = false;


        if (reasonText != null)
            reasonText.text = "Evaluating...";

        if(DialogueContainer != null && EvaluationDialogue != null)
            ShowHideEvaluationDialogue(true);

        if (correctnessText != null)
            correctnessText.text = "";


        string studentAnswer =
            studentAnswerInput.text;

        if (interactionController != null)
        {
            interactionController.ShowInteractionArea();

            interactionController.ShowPilotInteraction(
                studentAnswer
            );
        }

        string expectedAnswer = GetExpectedAnswer();

        if (string.IsNullOrWhiteSpace(expectedAnswer))
        {
            Debug.LogError(
                "RTRAnswerEvaluatorTester: Expected answer is empty."
            );

            if (reasonText != null)
                reasonText.text = "Expected answer is not configured.";

            if (DialogueContainer != null && EvaluationDialogue != null)
                ShowHideEvaluationDialogue(false);

            if (sendButton != null)
                sendButton.interactable = true;

            yield break;
        }

        Task<RTRValidationResult> evaluationTask =
            answerEvaluator.Evaluate(
                currentQuestion,
                studentAnswer,
                expectedAnswer
            );


        while (!evaluationTask.IsCompleted)
            yield return null;


        if (evaluationTask.IsFaulted)
        {
            Debug.LogError(
                "RTR Evaluation Exception:\n" +
                evaluationTask.Exception
            );


            if (reasonText != null)
            {
                reasonText.text =
                    "Evaluation failed.";
            }

            if (DialogueContainer != null && EvaluationDialogue != null)
                ShowHideEvaluationDialogue(false);


            if (correctnessText != null)
                correctnessText.text = "";


            if (sendButton != null)
                sendButton.interactable = true;


            yield break;
        }


        RTRValidationResult result =
            evaluationTask.Result;


        if (result == null)
        {
            Debug.LogError(
                "RTRAnswerEvaluatorTester: " +
                "Evaluator returned null."
            );


            if (reasonText != null)
            {
                reasonText.text =
                    "No evaluation result received.";
            }
            if (DialogueContainer != null && EvaluationDialogue != null)
                ShowHideEvaluationDialogue(false);

            if (correctnessText != null)
                correctnessText.text = "";


            if (sendButton != null)
                sendButton.interactable = true;


            yield break;
        }

        // Save evaluation data for non-interaction questions.
        if (!currentQuestion.requiresATCInteraction)
        {
            currentQuestion.studentAnswer = studentAnswer;
            currentQuestion.isCorrectAnswer = result.correctness;
            currentQuestion.explanation = result.reason;

            Debug.Log(
                "RTRAnswerEvaluatorTester: Saved evaluation to QuestionData.\n" +
                "Question: " + currentQuestion.question +
                "\nStudent Answer: " + currentQuestion.studentAnswer +
                "\nCorrect: " + currentQuestion.isCorrectAnswer +
                "\nExplanation: " + currentQuestion.explanation
            );
        }


        // Save evaluation data for the current question or interaction.
        if (currentQuestion.requiresATCInteraction)
        {
            RTRInteractionData currentInteraction =
                questionNavigator != null
                    ? questionNavigator.CurrentInteraction
                    : null;

            if (currentInteraction != null)
            {
                currentInteraction.studentAnswer = studentAnswer;
                currentInteraction.isCorrectAnswer = result.correctness;
                currentInteraction.explanation = result.reason;
                currentInteraction.hasBeenAttempted = true;
            }
        }
        else
        {
            currentQuestion.studentAnswer = studentAnswer;
            currentQuestion.isCorrectAnswer = result.correctness;
            currentQuestion.explanation = result.reason;
        }

        // Record a correct answer in the current session.
        // Incorrect submissions are counted by RTRMistakeTracker.
        if (result.correctness && PaperManager.Instance != null)
        {
            PaperManager.Instance.RegisterCorrectAnswer();
        }

        // --------------------------------------------------
        // Display Correctness
        // --------------------------------------------------

        if (correctnessText != null)
        {
            correctnessText.text =
                result.correctness
                    ? "Correct"
                    : "Incorrect";
        }


        //if (interactionController != null)
        //{
        //    string atcResponse =
        //        result.correctness
        //            ? currentQuestion.correctATCResponse
        //            : currentQuestion.incorrectATCResponse;

        //    interactionController.ShowATCInteraction(
        //        atcResponse
        //    );

        //    if (localTTS != null)
        //    {
        //        localTTS.Speak(atcResponse);
        //    }
        //}

        // --------------------------------------------------
        // Display Reason
        // --------------------------------------------------

        if (reasonText != null)
        {
            reasonText.text =
                result.reason;
        }

        if (DialogueContainer != null && EvaluationDialogue != null)
            ShowHideEvaluationDialogue(false);

        // Count incorrect answers for both normal questions and ATC interactions.
        if (!result.correctness && mistakeTracker != null)
        {
            mistakeTracker.RegisterMistake();

            // Stop processing if the exam has ended.
            if (mistakeTracker.ExamEnded)
                yield break;
        }

        // --------------------------------------------------
        // Move to Next Question
        // --------------------------------------------------

        if (!currentQuestion.requiresATCInteraction)
        {

            if (questionStatusTracker != null &&
             questionNavigator != null)
            {
                questionStatusTracker.SetQuestionResult(
                    questionNavigator.GetGlobalQuestionNumber(),
                    result.correctness
                );
            }

            Debug.Log(
                "RTRAnswerEvaluatorTester: " +
                "Correct non-interaction question. " +
                "Moving to next question."
            );

            if (questionNavigator != null)
            {
                questionNavigator.NextQuestion();
            }
            if (interactionController != null)
            {
                interactionController.HideInteractionArea();
            }

            yield break;
        }


        // --------------------------------------------------
        // Debug
        // --------------------------------------------------

        Debug.Log(
            "RTR Evaluation Result\n" +
            "Score: " + result.score +
            "\nCorrectness: " +
            result.correctness +
            "\nSeverity: " +
            result.severity +
            "\nReason: " +
            result.reason
        );


        // --------------------------------------------------
        // INTERACTION ANSWER PROGRESSION
        // --------------------------------------------------

        if (result.correctness)
        {
            if (questionNavigator != null &&
                questionNavigator.HasNextInteraction())
            {
                questionNavigator.NextInteraction();

                // Update the expected answer for the new interaction.
                RefreshExpectedAnswerInput();

                // Clear the previous evaluation result.
                //if (reasonText != null)
                //    reasonText.text = "";

                //if (correctnessText != null)
                //    correctnessText.text = "";

                if (sendButton != null)
                    sendButton.interactable = true;

                yield break;
            }

            // Correct answer on the final interaction.
            if (questionNavigator != null)
            {
                if (questionStatusTracker != null)
                {
                    questionStatusTracker.SetQuestionResult(
                        questionNavigator.GetGlobalQuestionNumber(),
                        true
                    );
                }

                questionNavigator.NextQuestion();
            }

            if (interactionController != null)
                interactionController.HideInteractionArea();

            yield break;
        }

        // Incorrect answer: stay on the current interaction.
        RTRInteractionData interaction =
            questionNavigator != null
                ? questionNavigator.CurrentInteraction
                : null;

        if (interaction != null)
        {
            // Display the configured ATC response.
            if (interactionController != null &&
                !string.IsNullOrWhiteSpace(
                    interaction.atcWrongAnswerResponse))
            {
                interactionController.ShowATCInteraction(
                    interaction.atcWrongAnswerResponse
                );

                interactionController.PlayInteractionAudio(
                   interaction.atcWrongAnswerAudio
               );
            }

            Debug.Log(
                "RTR: Incorrect answer. Staying on the current interaction."
            );
        }
        else
        {
            Debug.LogWarning(
                "RTR: Cannot display wrong-answer response because " +
                "the current interaction is unavailable."
            );
        }

        if (sendButton != null)
            sendButton.interactable = true;

        yield break;
    }



    private string GetExpectedAnswer()
    {
        if (currentQuestion == null)
            return string.Empty;

        if (currentQuestion.requiresATCInteraction)
        {
            if (questionNavigator == null ||
                questionNavigator.CurrentInteraction == null)
            {
                Debug.LogError(
                    "RTRAnswerEvaluatorTester: Current interaction is not assigned."
                );

                return string.Empty;
            }

            return questionNavigator.CurrentInteraction.expectedAnswer;
        }

        return currentQuestion.answer;
    }


    private class AlgorithmicAnswerEvaluator : IAnswerEvaluator
    {
        private const string AlgorithmicEvaluatorUrl =
            "http://127.0.0.1:5000/algorithmic_evaluate";

        public async Task<RTRValidationResult> Evaluate(
            QuestionData question,
            string studentAnswer,
            string expectedAnswer)
        {
            AlgorithmicEvaluationRequest requestData =
                new AlgorithmicEvaluationRequest
                {
                    expected_answer = expectedAnswer,
                    student_answer = studentAnswer
                };

            string requestJson =
                JsonUtility.ToJson(requestData);

            using (UnityWebRequest request = new UnityWebRequest(
                AlgorithmicEvaluatorUrl,
                UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(requestJson));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader(
                    "Content-Type",
                    "application/json");

                UnityWebRequestAsyncOperation operation =
                    request.SendWebRequest();

                while (!operation.isDone)
                    await Task.Yield();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    throw new Exception(
                        "RapidFuzz evaluation failed: " + request.error +
                        "\nResponse: " + request.downloadHandler.text);
                }

                RTRValidationResult result =
                    JsonUtility.FromJson<RTRValidationResult>(
                        request.downloadHandler.text);

                if (result == null)
                    throw new Exception(
                        "RapidFuzz evaluator returned invalid JSON.");

                return result;
            }
        }

    }


    // ==================================================
    // ONLINE ANSWER EVALUATOR
    // ==================================================

    private class OnlineAnswerEvaluator : IAnswerEvaluator
    {
        private readonly string spaceUrl;
        private readonly string hfToken;
        private readonly RTRApiCostTracker apiCostTracker;

        public OnlineAnswerEvaluator(
            string spaceUrl,
            string hfToken,
            RTRApiCostTracker apiCostTracker
        )
        {
            this.spaceUrl = spaceUrl;
            this.hfToken = hfToken;
            this.apiCostTracker = apiCostTracker;
        }


        public async Task<RTRValidationResult> Evaluate(
            QuestionData question,
            string studentAnswer,
            string expectedAnswer
        )
        {
            OnlineEvaluationRequest requestData =
                new OnlineEvaluationRequest
                {
                    question =
                        question != null
                            ? question.question
                            : string.Empty,

                    expected_answer =
                        expectedAnswer,

                    student_answer =
                        studentAnswer
                };


            string requestJson =
                JsonUtility.ToJson(
                    new GradioRequest
                    {
                        data = new string[]
                        {
                            requestData.question,
                            requestData.expected_answer,
                            requestData.student_answer
                        }
                    }
                );


            Debug.Log(
                "Sending ONLINE RTR evaluation request " +
                "(question, expected answer, and student answer only)."
            );


            string submitUrl =
                spaceUrl +
                "/gradio_api/call/evaluate_answer";


            using (UnityWebRequest request =
                   new UnityWebRequest(
                       submitUrl,
                       "POST"))
            {
                byte[] body =
                    Encoding.UTF8.GetBytes(
                        requestJson
                    );


                request.uploadHandler =
                    new UploadHandlerRaw(body);


                request.downloadHandler =
                    new DownloadHandlerBuffer();


                request.SetRequestHeader(
                    "Content-Type",
                    "application/json"
                );


                if (!string.IsNullOrEmpty(hfToken))
                {
                    request.SetRequestHeader(
                        "Authorization",
                        "Bearer " + hfToken
                    );
                }


                var operation =
                    request.SendWebRequest();


                while (!operation.isDone)
                    await Task.Yield();


                if (request.result !=
                    UnityWebRequest.Result.Success)
                {
                    throw new Exception(
                        "Online RTR API Error:\n" +
                        request.error +
                        "\n\nResponse:\n" +
                        request.downloadHandler.text
                    );
                }


                string response =
                    request.downloadHandler.text;


                Debug.Log(
                    "ONLINE RTR Submission Response:\n" +
                    response
                );


                GradioEventResponse eventResponse =
                    JsonUtility.FromJson<
                        GradioEventResponse
                    >(response);


                if (string.IsNullOrEmpty(
                    eventResponse.event_id))
                {
                    throw new Exception(
                        "Gradio did not return an event ID."
                    );
                }


                return await GetOnlineResult(
                    eventResponse.event_id
                );
            }
        }


        private async Task<RTRValidationResult>
            GetOnlineResult(
                string eventId
            )
        {
            string resultUrl =
                spaceUrl +
                "/gradio_api/call/evaluate_answer/" +
                eventId;


            using (UnityWebRequest request =
                   UnityWebRequest.Get(resultUrl))
            {
                if (!string.IsNullOrEmpty(hfToken))
                {
                    request.SetRequestHeader(
                        "Authorization",
                        "Bearer " + hfToken
                    );
                }


                var operation =
                    request.SendWebRequest();


                while (!operation.isDone)
                    await Task.Yield();


                if (request.result !=
                    UnityWebRequest.Result.Success)
                {
                    throw new Exception(
                        "Online RTR Result Error:\n" +
                        request.error +
                        "\n\nResponse:\n" +
                        request.downloadHandler.text
                    );
                }


                string response =
                    request.downloadHandler.text;


                Debug.Log(
                    "ONLINE RTR Final Response:\n" +
                    response
                );


                string jsonResult =
                    ExtractResultJson(
                        response
                    );


                if (string.IsNullOrEmpty(
                    jsonResult))
                {
                    throw new Exception(
                        "Could not extract evaluation JSON."
                    );
                }


                OnlineEvaluationResponse compactResult =
                    JsonUtility.FromJson<OnlineEvaluationResponse>(jsonResult);

                if (compactResult == null ||
                    !jsonResult.Contains("\"correctness\"") ||
                    string.IsNullOrWhiteSpace(compactResult.reasoning))
                {
                    throw new Exception(
                        "Online RTR response must include correctness and reasoning:\n" +
                        jsonResult);
                }

                // Add the LLM cost returned by app.py to the session total.
                if (compactResult.cost_available && apiCostTracker != null)
                {
                    apiCostTracker.RecordLLMCost(
                        compactResult.llm_cost_usd
                    );
                }

                // Adapt the compact online response to the shared result contract
                // consumed by the tester and other evaluator modes.
                return new RTRValidationResult
                {
                    correctness = compactResult.correctness,
                    score = compactResult.correctness ? 100 : 0,
                    severity = compactResult.correctness ? "none" : "major",
                    reason = compactResult.reasoning
                };
            }
        }






        private string ExtractResultJson(
            string response
        )
        {
            if (string.IsNullOrEmpty(response))
                return null;


            string[] lines =
                response.Split(
                    new[]
                    {
                        '\n',
                        '\r'
                    },
                    StringSplitOptions
                        .RemoveEmptyEntries
                );


            foreach (string line in lines)
            {
                string trimmedLine =
                    line.Trim();


                if (!trimmedLine.StartsWith(
                    "data:"))
                {
                    continue;
                }


                string data =
                    trimmedLine
                        .Substring(5)
                        .Trim();


                if (string.IsNullOrEmpty(data))
                    continue;


                try
                {
                    string[] dataArray =
                        JsonHelper.FromJson<string>(
                            data
                        );


                    if (dataArray != null &&
                        dataArray.Length > 0)
                    {
                        return dataArray[0];
                    }
                }
                catch
                {
                    // Ignore non-result SSE data.
                }
            }


            return null;
        }
    }


    // ==================================================
    // ONLINE REQUEST DATA
    // ==================================================

    [Serializable]
    private class OnlineEvaluationRequest
    {
        public string question;
        public string expected_answer;
        public string student_answer;
    }


    [Serializable]
    private class OnlineEvaluationResponse
    {
        public bool correctness;
        public string reasoning;
        public double llm_cost_usd;
        public bool cost_available;
    }


    [Serializable]
    private class AlgorithmicEvaluationRequest
    {
        public string expected_answer;
        public string student_answer;
    }


    // ==================================================
    // JSON HELPER
    // ==================================================

    private static class JsonHelper
    {
        [Serializable]
        private class Wrapper<T>
        {
            public T[] Items;
        }


        public static T[] FromJson<T>(
            string json
        )
        {
            string wrappedJson =
                "{\"Items\":" +
                json +
                "}";


            Wrapper<T> wrapper =
                JsonUtility.FromJson<
                    Wrapper<T>
                >(wrappedJson);


            return wrapper.Items;
        }
    }


    // ==================================================
    // CLEANUP
    // ==================================================

    private void OnDestroy()
    {
        if (sendButton != null)
            sendButton.onClick.RemoveListener(
                SendAnswer
            );
    }
}

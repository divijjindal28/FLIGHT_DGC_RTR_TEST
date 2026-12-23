
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RTRQuestionStatusTracker : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RTRDataSetUIController uiController;
    [SerializeField] private GameObject questionSquarePrefab;
    [SerializeField] private Transform squareContainer;

    [Header("Colors")]
    [SerializeField] private Color unansweredColor = Color.white;
    [SerializeField] private Color correctColor = Color.green;
    [SerializeField] private Color incorrectColor = Color.red;

    // Global question number -> square Image.
    private readonly Dictionary<int, Image> questionSquares =
        new Dictionary<int, Image>();

    private Canvas tooltipCanvas;
    private RectTransform tooltipCanvasRect;
    private RectTransform tooltipPanel;
    private TMP_Text answerTooltipBody;
    private HorizontalLayoutGroup interactionColumnsLayout;
    private ContentSizeFitter interactionColumnsSizeFitter;
    private Coroutine hideTooltipCoroutine;

    private void Start()
    {
        CreateQuestionSquares();
    }

    private void CreateQuestionSquares()
    {
        questionSquares.Clear();

        if (uiController == null)
        {
            Debug.LogError(
                "[RTRQuestionStatusTracker] UI Controller is not assigned."
            );
            return;
        }

        if (questionSquarePrefab == null)
        {
            Debug.LogError(
                "[RTRQuestionStatusTracker] Question square prefab is not assigned."
            );
            return;
        }

        if (squareContainer == null)
        {
            Debug.LogError(
                "[RTRQuestionStatusTracker] Square container is not assigned."
            );
            return;
        }

        RTRDataSet dataSet = uiController.DataSet;

        if (dataSet == null || dataSet.phase == null)
        {
            Debug.LogError(
                "[RTRQuestionStatusTracker] RTR DataSet or phase list is missing."
            );
            return;
        }

        CreateAnswerTooltip();

        int globalQuestionNumber = 0;

        foreach (PhaseElement phaseElement in dataSet.phase)
        {
            if (phaseElement == null ||
                phaseElement.flightPhaseData == null ||
                phaseElement.flightPhaseData.questions == null)
            {
                Debug.LogWarning(
                    "[RTRQuestionStatusTracker] Skipping a phase with missing question data."
                );
                continue;
            }

            foreach (QuestionData question in
                     phaseElement.flightPhaseData.questions)
            {
                if (question == null)
                {
                    Debug.LogWarning(
                        "[RTRQuestionStatusTracker] Skipping a null question."
                    );
                    continue;
                }

                globalQuestionNumber++;

                GameObject squareObject = Instantiate(
                    questionSquarePrefab,
                    squareContainer
                );

                squareObject.name =
                    "QuestionStatus_" + globalQuestionNumber;

                Image squareImage =
                    squareObject.GetComponent<Image>();

                if (squareImage == null)
                {
                    Debug.LogError(
                        "[RTRQuestionStatusTracker] Prefab root needs an Image component."
                    );

                    Destroy(squareObject);
                    continue;
                }

                squareImage.color = unansweredColor;

                TMP_Text numberText =
                    squareObject.GetComponentInChildren<TMP_Text>(true);

                if (numberText != null)
                {
                    numberText.text =
                        globalQuestionNumber.ToString();
                }
                else
                {
                    Debug.LogWarning(
                        "[RTRQuestionStatusTracker] No TMP_Text found in square " +
                        globalQuestionNumber
                    );
                }

                questionSquares[globalQuestionNumber] =
                    squareImage;

                if (tooltipPanel != null)
                {
                    RTRQuestionIndicatorHover hoverHandler =
                        squareObject.AddComponent<RTRQuestionIndicatorHover>();
                    hoverHandler.Initialize(this, question, false);
                }
            }
        }

        Debug.Log(
            "[RTRQuestionStatusTracker] Created " +
            globalQuestionNumber + " question squares."
        );
    }

    public void SetQuestionResult(
        int globalQuestionNumber,
        bool isCorrect)
    {
        if (!questionSquares.TryGetValue(
                globalQuestionNumber,
                out Image squareImage))
        {
            Debug.LogWarning(
                "[RTRQuestionStatusTracker] No square found for question " +
                globalQuestionNumber
            );
            return;
        }

        squareImage.color =
            isCorrect ? correctColor : incorrectColor;

        Debug.Log(
            "[RTRQuestionStatusTracker] Question " +
            globalQuestionNumber + " marked " +
            (isCorrect ? "CORRECT" : "INCORRECT") + "."
        );
    }

    private void CreateAnswerTooltip()
    {
        tooltipCanvas = squareContainer.GetComponentInParent<Canvas>();
        if (tooltipCanvas == null)
        {
            Debug.LogWarning(
                "[RTRQuestionStatusTracker] Could not find a Canvas for answer tooltips."
            );
            return;
        }

        tooltipCanvasRect = tooltipCanvas.transform as RectTransform;
        if (tooltipCanvasRect == null)
            return;

        GameObject panelObject = new GameObject(
            "Question Answer Tooltip",
            typeof(RectTransform),
            typeof(Image),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(Outline)
        );
        panelObject.transform.SetParent(tooltipCanvas.transform, false);
        tooltipPanel = panelObject.GetComponent<RectTransform>();
        tooltipPanel.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipPanel.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipPanel.pivot = new Vector2(0.5f, 0f);
        tooltipPanel.sizeDelta = new Vector2(380f, 0f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.08f, 0.11f, 0.15f, 0.97f);
        panelImage.raycastTarget = true;

        Outline outline = panelObject.GetComponent<Outline>();
        outline.effectColor = new Color(0.30f, 0.37f, 0.45f, 1f);
        outline.effectDistance = new Vector2(1f, -1f);

        VerticalLayoutGroup layout = panelObject.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 12, 12);
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter sizeFitter = panelObject.GetComponent<ContentSizeFitter>();
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        CreateTooltipLabel(
            panelObject.transform,
            "Expected answer and your answer",
            16,
            true);
        GameObject columnsObject = new GameObject(
            "Interaction answer columns",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter)
        );
        columnsObject.transform.SetParent(panelObject.transform, false);
        interactionColumnsLayout =
            columnsObject.GetComponent<HorizontalLayoutGroup>();
        interactionColumnsLayout.padding = new RectOffset(0, 0, 0, 0);
        interactionColumnsLayout.spacing = 18f;
        interactionColumnsLayout.childAlignment = TextAnchor.UpperLeft;
        interactionColumnsLayout.childControlWidth = true;
        interactionColumnsLayout.childControlHeight = true;
        interactionColumnsLayout.childForceExpandWidth = false;
        interactionColumnsLayout.childForceExpandHeight = false;
        interactionColumnsSizeFitter =
            columnsObject.GetComponent<ContentSizeFitter>();
        interactionColumnsSizeFitter.horizontalFit =
            ContentSizeFitter.FitMode.PreferredSize;
        interactionColumnsSizeFitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        RTRQuestionIndicatorHover tooltipHover =
            panelObject.AddComponent<RTRQuestionIndicatorHover>();
        tooltipHover.Initialize(this, null, true);
        panelObject.SetActive(false);
    }

    private static TMP_Text CreateTooltipLabel(
        Transform parent,
        string initialText,
        float fontSize,
        bool isHeading)
    {
        GameObject labelObject = new GameObject(
            isHeading ? initialText : "Answer text",
            typeof(RectTransform),
            typeof(TextMeshProUGUI),
            typeof(LayoutElement),
            typeof(ContentSizeFitter)
        );
        labelObject.transform.SetParent(parent, false);

        TMP_Text label = labelObject.GetComponent<TMP_Text>();
        label.text = initialText;
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize;
        label.fontStyle = isHeading ? FontStyles.Bold : FontStyles.Normal;
        label.color = isHeading
            ? new Color(0.72f, 0.83f, 0.94f, 1f)
            : Color.white;
        label.enableWordWrapping = true;
        label.raycastTarget = false;

        LayoutElement layout = labelObject.GetComponent<LayoutElement>();
        layout.preferredWidth = 350f;
        layout.minHeight = isHeading ? 22f : 24f;

        ContentSizeFitter sizeFitter =
            labelObject.GetComponent<ContentSizeFitter>();
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return label;
    }

    public void ShowAnswerTooltip(QuestionData question, RectTransform indicator)
    {
        if (question == null || indicator == null || tooltipPanel == null)
            return;

        CancelTooltipHide();
        PopulateAnswerTooltip(question);

        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();

        Vector3[] corners = new Vector3[4];
        indicator.GetWorldCorners(corners);
        Vector3 topCenter = (corners[1] + corners[2]) * 0.5f;
        Camera eventCamera = tooltipCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : tooltipCanvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                tooltipCanvasRect,
                RectTransformUtility.WorldToScreenPoint(eventCamera, topCenter),
                eventCamera,
                out Vector2 localPoint))
        {
            return;
        }

        float halfWidth = tooltipPanel.rect.width * 0.5f;
        float height = tooltipPanel.rect.height;
        float x = Mathf.Clamp(
            localPoint.x,
            tooltipCanvasRect.rect.xMin + halfWidth + 8f,
            tooltipCanvasRect.rect.xMax - halfWidth - 8f);
        float y = Mathf.Min(
            localPoint.y + 6f,
            tooltipCanvasRect.rect.yMax - height - 8f);
        y = Mathf.Max(y, tooltipCanvasRect.rect.yMin + 8f);

        tooltipPanel.anchoredPosition = new Vector2(x, y);
    }

    private void PopulateAnswerTooltip(QuestionData question)
    {
        if (!question.requiresATCInteraction)
        {
            ClearInteractionAnswerColumns();
            answerTooltipBody = CreateTooltipLabel(
                interactionColumnsLayout.transform,
                "Expected answer:\n" +
                   (string.IsNullOrWhiteSpace(question.answer)
                       ? "No expected answer provided."
                       : question.answer) +
                   "\n\nYour answer:\n" +
                   (string.IsNullOrWhiteSpace(question.studentAnswer)
                       ? "No answer submitted yet."
                       : question.studentAnswer),
                15,
                false);
            ConfigureAnswerColumn(answerTooltipBody);
            return;
        }

        if (question.interactions == null || question.interactions.Count == 0)
        {
            ClearInteractionAnswerColumns();
            answerTooltipBody = CreateTooltipLabel(
                interactionColumnsLayout.transform,
                "This question has no interaction answers.",
                15,
                false);
            ConfigureAnswerColumn(answerTooltipBody);
            return;
        }

        ClearInteractionAnswerColumns();
        for (int index = 0; index < question.interactions.Count; index++)
        {
            RTRInteractionData interaction = question.interactions[index];
            if (interaction == null)
                continue;

            GameObject columnObject = new GameObject(
                "Interaction " + (index + 1),
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement)
            );
            columnObject.transform.SetParent(
                interactionColumnsLayout.transform,
                false);

            VerticalLayoutGroup columnLayout =
                columnObject.GetComponent<VerticalLayoutGroup>();
            columnLayout.spacing = 8f;
            columnLayout.childAlignment = TextAnchor.UpperLeft;
            columnLayout.childControlWidth = true;
            columnLayout.childControlHeight = true;
            columnLayout.childForceExpandWidth = true;
            columnLayout.childForceExpandHeight = false;

            LayoutElement columnElement = columnObject.GetComponent<LayoutElement>();
            columnElement.preferredWidth = 250f;
            columnElement.minWidth = 180f;

            CreateTooltipLabel(
                columnObject.transform,
                "Interaction " + (index + 1),
                15,
                true);
            CreateTooltipLabel(
                columnObject.transform,
                "Expected answer:\n" +
                    (string.IsNullOrWhiteSpace(interaction.expectedAnswer)
                        ? "No expected answer provided."
                        : interaction.expectedAnswer),
                14,
                false);
            CreateTooltipLabel(
                columnObject.transform,
                "Your answer:\n" +
                    (interaction.hasBeenAttempted
                        ? (string.IsNullOrWhiteSpace(interaction.studentAnswer)
                            ? "(empty answer)"
                            : interaction.studentAnswer)
                        : "Not attempted yet."),
                14,
                false);
        }
        Canvas.ForceUpdateCanvases();
    }

    private void ClearInteractionAnswerColumns()
    {
        if (interactionColumnsLayout == null)
            return;

        for (int index = interactionColumnsLayout.transform.childCount - 1;
             index >= 0;
             index--)
        {
            Destroy(interactionColumnsLayout.transform.GetChild(index).gameObject);
        }
    }

    private static void ConfigureAnswerColumn(TMP_Text label)
    {
        if (label == null)
            return;

        LayoutElement layout = label.GetComponent<LayoutElement>();
        if (layout != null)
        {
            layout.preferredWidth = 350f;
            layout.minWidth = 180f;
        }
    }

    public void KeepAnswerTooltipVisible()
    {
        CancelTooltipHide();
    }

    public void ScheduleAnswerTooltipHide()
    {
        CancelTooltipHide();
        hideTooltipCoroutine = StartCoroutine(HideTooltipAfterPointerLeaves());
    }

    private System.Collections.IEnumerator HideTooltipAfterPointerLeaves()
    {
        yield return new WaitForSecondsRealtime(0.18f);
        if (tooltipPanel != null)
            tooltipPanel.gameObject.SetActive(false);
        hideTooltipCoroutine = null;
    }

    private void CancelTooltipHide()
    {
        if (hideTooltipCoroutine == null)
            return;

        StopCoroutine(hideTooltipCoroutine);
        hideTooltipCoroutine = null;
    }
}

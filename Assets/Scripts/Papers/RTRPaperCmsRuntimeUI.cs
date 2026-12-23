using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class RTRPaperCmsRuntimeUI : MonoBehaviour
{
    private enum CmsScreen
    {
        Paper,
        Aircraft,
        Frequencies,
        Metar,
        Phases,
        Questions,
        Question,
        Interactions,
        Interaction
    }

    private RTRPaperSelectionMenu paperSelectionMenu;
    private GameObject cmsPanel;
    private Transform formContent;
    private TMP_Text statusText;
    private TMP_Text progressText;
    private TMP_Text titleText;
    private Button backButton;
    private Button nextButton;
    private Button saveButton;
    private RTRPaperJson draft;
    private string editingPaperPath;
    private CmsScreen currentScreen;
    private PaperPhaseJson selectedPhase;
    private PaperQuestionJson selectedQuestion;
    private PaperInteractionJson selectedInteraction;
    private readonly List<TMP_InputField> numericFields =
        new List<TMP_InputField>();
    private readonly List<Func<bool>> numericValidators =
        new List<Func<bool>>();
    private readonly List<string> numericLabels = new List<string>();

    private static readonly Color PanelColor = new Color(0.98f, 0.985f, 0.99f, 1f);
    private static readonly Color ControlColor = new Color(0.94f, 0.955f, 0.97f, 1f);
    private static readonly Color TextColor = new Color(0.12f, 0.15f, 0.19f, 1f);
    private static readonly Color FieldBorderColor = new Color(0.67f, 0.70f, 0.74f, 1f);
    private static readonly Color FocusBorderColor = new Color(0.12f, 0.48f, 0.82f, 1f);
    private static readonly Color ButtonColor = new Color(0.12f, 0.40f, 0.68f, 1f);
    private static readonly string[] FlightPhaseOptions =
        { "General", "PreDeparture", "EnRoute", "Arrival" };

    public void Initialize(RTRPaperSelectionMenu selectionMenu)
    {
        if (paperSelectionMenu != null)
            return;

        paperSelectionMenu = selectionMenu;
        BuildCanvas();
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject(
            "RTR Paper CMS Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Button openButton = CreateButton(
            canvasObject.transform,
            "Create Paper",
            OpenCms,
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-28f, -28f),
            new Vector2(210f, 56f));
        openButton.gameObject.name = "Create Paper Button";

        cmsPanel = CreateUiObject("Paper CMS Panel", canvasObject.transform);
        Stretch(cmsPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        Image backdrop = cmsPanel.AddComponent<Image>();
        backdrop.color = new Color(0.08f, 0.10f, 0.13f, 0.58f);

        GameObject panel = CreateUiObject("CMS Window", cmsPanel.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.055f, 0.045f);
        panelRect.anchorMax = new Vector2(0.945f, 0.955f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = PanelColor;

        VerticalLayoutGroup panelLayout = panel.AddComponent<VerticalLayoutGroup>();
        panelLayout.padding = new RectOffset(24, 24, 20, 20);
        panelLayout.spacing = 12;
        panelLayout.childControlWidth = true;
        panelLayout.childControlHeight = true;
        panelLayout.childForceExpandWidth = true;
        panelLayout.childForceExpandHeight = false;

        titleText = CreateText(panel.transform, "Create an RTR Paper", 28, FontStyles.Bold);
        titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
        progressText = CreateText(panel.transform, "", 16, FontStyles.Normal);
        progressText.color = new Color(0.37f, 0.42f, 0.48f, 1f);
        progressText.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;

        GameObject scrollObject = CreateUiObject("CMS Scroll View", panel.transform);
        LayoutElement scrollLayout = scrollObject.AddComponent<LayoutElement>();
        scrollLayout.flexibleHeight = 1;
        scrollLayout.minHeight = 160;

        ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        GameObject viewport = CreateUiObject("Viewport", scrollObject.transform);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        Stretch(viewportRect, Vector2.zero, Vector2.one);
        // A transparent Graphic makes the whole viewport receive wheel and drag
        // events, including the gaps between controls.
        Image viewportImage = viewport.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        viewportImage.raycastTarget = true;
        viewport.AddComponent<RectMask2D>();
        scroll.viewport = viewportRect;

        GameObject scrollbarObject = CreateUiObject("Vertical Scrollbar", scrollObject.transform);
        RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = Vector2.one;
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.sizeDelta = new Vector2(16f, 0f);
        scrollbarRect.anchoredPosition = Vector2.zero;
        Image scrollbarTrack = scrollbarObject.AddComponent<Image>();
        scrollbarTrack.color = new Color(0.89f, 0.91f, 0.93f, 1f);
        GameObject scrollbarHandle = CreateUiObject("Handle", scrollbarObject.transform);
        RectTransform handleRect = scrollbarHandle.GetComponent<RectTransform>();
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = new Vector2(2f, 2f);
        handleRect.offsetMax = new Vector2(-2f, -2f);
        Image handleImage = scrollbarHandle.AddComponent<Image>();
        handleImage.color = new Color(0.62f, 0.68f, 0.74f, 1f);
        Scrollbar scrollbar = scrollbarObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.numberOfSteps = 0;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        viewportRect.offsetMax = new Vector2(-18f, 0f);

        GameObject content = CreateUiObject("Content", viewport.transform);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0, 0);
        VerticalLayoutGroup contentLayout = content.AddComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(4, 14, 4, 10);
        contentLayout.spacing = 10;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = contentRect;
        formContent = content.transform;

        statusText = CreateText(panel.transform, "", 18, FontStyles.Normal);
        statusText.color = new Color(0.58f, 0.36f, 0.06f, 1f);
        statusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 28;

        GameObject footer = CreateUiObject("CMS Actions", panel.transform);
        HorizontalLayoutGroup footerLayout = footer.AddComponent<HorizontalLayoutGroup>();
        footerLayout.spacing = 12;
        footerLayout.childControlHeight = true;
        footerLayout.childControlWidth = true;
        footerLayout.childForceExpandWidth = false;
        footerLayout.childForceExpandHeight = false;
        footer.AddComponent<LayoutElement>().preferredHeight = 54;

        backButton = CreateButton(footer.transform, "Back", GoBack,
            Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(120, 48), new Color(0.86f, 0.88f, 0.90f, 1f));
        nextButton = CreateButton(footer.transform, "Continue", GoNext,
            Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(150, 48));
        saveButton = CreateButton(footer.transform, "Save Paper", SavePaper,
            Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(150, 48));
        CreateButton(footer.transform, "Cancel", CloseCms,
            Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(120, 48), new Color(0.86f, 0.88f, 0.90f, 1f));

        cmsPanel.SetActive(false);
    }

    private void OpenCms()
    {
        draft = CreateEmptyPaper();
        editingPaperPath = null;
        selectedPhase = null;
        selectedQuestion = null;
        selectedInteraction = null;
        ShowEditor("Create an RTR Paper", "Save Paper",
            "Create the paper details, then add its phases and questions.");
    }

    public void OpenForUpdate(string paperPath)
    {
        if (!RTRPaperFileStore.TryRead(
                paperPath,
                out RTRPaperJson savedPaper,
                out string error))
        {
            Debug.LogError("Could not open paper for update: " + error, this);
            return;
        }

        // The form edits a private copy until the user presses Update Paper.
        draft = JsonUtility.FromJson<RTRPaperJson>(JsonUtility.ToJson(savedPaper));
        editingPaperPath = paperPath;
        selectedPhase = null;
        selectedQuestion = null;
        selectedInteraction = null;
        foreach (PaperPhaseJson phase in draft.phases)
        {
            phase.mapSourcePath = RTRPaperFileStore.ResolveMediaPath(
                paperPath, phase.mapFile);
            foreach (PaperQuestionJson question in phase.questions)
            {
                foreach (PaperInteractionJson interaction in question.interactions)
                {
                    interaction.atcAudioSourcePath = RTRPaperFileStore.ResolveMediaPath(
                        paperPath, interaction.atcAudioFile);
                    interaction.atcWrongAnswerAudioSourcePath =
                        RTRPaperFileStore.ResolveMediaPath(
                            paperPath, interaction.atcWrongAnswerAudioFile);
                }
            }
        }

        ShowEditor("Update RTR Paper", "Update Paper",
            "Edit the paper details, phases, questions, and interactions.");
    }

    private void ShowEditor(string title, string saveLabel, string status)
    {
        currentScreen = CmsScreen.Paper;
        numericFields.Clear();
        numericValidators.Clear();
        numericLabels.Clear();
        cmsPanel.SetActive(true);
        titleText.text = title;
        TMP_Text saveLabelText = saveButton.GetComponentInChildren<TMP_Text>();
        if (saveLabelText != null)
            saveLabelText.text = saveLabel;
        statusText.text = status;
        RebuildForm();
    }

    private void CloseCms()
    {
        if (cmsPanel != null)
            cmsPanel.SetActive(false);
    }

    private void RebuildForm()
    {
        for (int i = formContent.childCount - 1; i >= 0; i--)
            Destroy(formContent.GetChild(i).gameObject);
        numericFields.Clear();
        switch (currentScreen)
        {
            case CmsScreen.Paper: BuildPaperScreen(); break;
            case CmsScreen.Aircraft: BuildAircraftScreen(); break;
            case CmsScreen.Frequencies: BuildFrequencyScreen(); break;
            case CmsScreen.Metar: BuildMetarScreen(); break;
            case CmsScreen.Phases: BuildPhasesScreen(); break;
            case CmsScreen.Questions: BuildQuestionsScreen(); break;
            case CmsScreen.Question: BuildQuestionScreen(); break;
            case CmsScreen.Interactions: BuildInteractionsScreen(); break;
            case CmsScreen.Interaction: BuildInteractionScreen(); break;
        }
        UpdateProgress();
        UpdateNavigation();
    }

    private void BuildPaperScreen()
    {
        AddSection("Paper identity");
        AddTextField(formContent, "Paper title", draft.title,
            value => draft.title = value);
        AddInfoCard("Start with the title, then use Continue to enter the aircraft and operational details.");
    }

    private void BuildAircraftScreen()
    {
        PaperAircraftJson aircraft = draft.aircraftInformation;
        AddSection("Aircraft information");
        AddTextField(formContent, "Callsign", aircraft.callSign, value => aircraft.callSign = value);
        AddTextField(formContent, "Aircraft type", aircraft.type, value => aircraft.type = value);
        AddTextField(formContent, "Operator", aircraft.operatorName, value => aircraft.operatorName = value);
        AddTextField(formContent, "Registration", aircraft.registration, value => aircraft.registration = value);
        AddTextField(formContent, "Departure", aircraft.departure, value => aircraft.departure = value);
        AddTextField(formContent, "Destination", aircraft.destination, value => aircraft.destination = value);
        AddTextField(formContent, "Route", aircraft.route, value => aircraft.route = value);
        AddTextField(formContent, "Level", aircraft.level, value => aircraft.level = value);
        AddTextField(formContent, "Flight rules", aircraft.flightRules, value => aircraft.flightRules = value);
        AddIntegerField(formContent, "Squawk", aircraft.squawk, value => aircraft.squawk = value);
        AddTextField(formContent, "Other aircraft information", aircraft.otherInfo,
            value => aircraft.otherInfo = value, true);
    }

    private void BuildFrequencyScreen()
    {
        AddSection("Base frequencies (MHz)");
        AddFrequencyFields(draft.baseFrequency, "Base");
        AddSection("Destination frequencies (MHz)");
        AddFrequencyFields(draft.destinationFrequency, "Destination");
    }

    private void BuildMetarScreen()
    {
        PaperMetarJson metar = draft.metarInformation;
        AddSection("METAR information");
        AddTextField(formContent, "Station", metar.station, value => metar.station = value);
        AddTextField(formContent, "Time", metar.time, value => metar.time = value);
        AddTextField(formContent, "Wind", metar.wind, value => metar.wind = value);
        AddTextField(formContent, "Visibility", metar.visibility, value => metar.visibility = value);
        AddFloatField(formContent, "Temperature", metar.temperature, value => metar.temperature = value);
        AddFloatField(formContent, "Dewpoint", metar.dewpoint, value => metar.dewpoint = value);
        AddFloatField(formContent, "QNH", metar.qnh, value => metar.qnh = value);
        AddTextField(formContent, "Weather", metar.weather, value => metar.weather = value);
        AddTextField(formContent, "Trend", metar.trend, value => metar.trend = value);
        AddTextField(formContent, "Other METAR information", metar.otherInfo,
            value => metar.otherInfo = value, true);
    }

    private void BuildPhasesScreen()
    {
        AddSection("Phases");
        AddInfoCard("Each phase contains its own map and question list.");
        CreateButton(formContent, "+ Add phase", AddPhase,
            Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(180, 44));
        for (int i = 0; i < draft.phases.Count; i++)
            BuildPhaseSummary(draft.phases[i], i);
    }

    private void BuildPhaseSummary(PaperPhaseJson phase, int index)
    {
        GameObject card = CreateSectionCard(formContent, "Phase " + (index + 1));
        AddDropdownField(card.transform, "Flight phase", phase.flightPhase,
            FlightPhaseOptions, value => phase.flightPhase = value);
        string mapName = string.IsNullOrEmpty(phase.mapSourcePath)
            ? "No map selected"
            : System.IO.Path.GetFileName(phase.mapSourcePath);
        AddInfoCard("Questions: " + phase.questions.Count + "    •    Map: " + mapName,
            card.transform);
        AddMediaPicker(card.transform, "Choose map image", true,
            () => phase.mapSourcePath,
            value => phase.mapSourcePath = value);
        CreateButton(card.transform, "Open questions (" + phase.questions.Count + ")",
            () => OpenPhase(phase), Vector2.zero, Vector2.one,
            new Vector2(0, 0.5f), Vector2.zero, new Vector2(230, 42));
        CreateButton(card.transform, "Remove phase",
            () => RemovePhase(phase), Vector2.zero, Vector2.one,
            new Vector2(0, 0.5f), Vector2.zero, new Vector2(160, 40),
            new Color(0.55f, 0.20f, 0.20f, 1f));
    }

    private void BuildQuestionsScreen()
    {
        AddSection("Questions in " + selectedPhase.flightPhase);
        AddInfoCard("This phase has " + selectedPhase.questions.Count + " question(s).");
        CreateButton(formContent, "+ Add question", AddQuestion,
            Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(190, 44));
        for (int i = 0; i < selectedPhase.questions.Count; i++)
            BuildQuestionSummary(selectedPhase.questions[i], i);
    }

    private void BuildQuestionSummary(PaperQuestionJson question, int index)
    {
        GameObject card = CreateSectionCard(formContent, "Question " + (index + 1));
        AddInfoCard(question.question, card.transform);
        AddInfoCard("Scenario: " + question.scenarioType + "    •    Interactions: " +
            question.interactions.Count, card.transform);
        CreateButton(card.transform, "Edit question",
            () => OpenQuestion(question), Vector2.zero, Vector2.one,
            new Vector2(0, 0.5f), Vector2.zero, new Vector2(170, 40));
        CreateButton(card.transform, "Manage interactions (" + question.interactions.Count + ")",
            () => OpenInteractions(question), Vector2.zero, Vector2.one,
            new Vector2(0, 0.5f), Vector2.zero, new Vector2(260, 40));
        CreateButton(card.transform, "Remove question",
            () => RemoveQuestion(question), Vector2.zero, Vector2.one,
            new Vector2(0, 0.5f), Vector2.zero, new Vector2(170, 40),
            new Color(0.55f, 0.20f, 0.20f, 1f));
    }

    private void BuildQuestionScreen()
    {
        int index = selectedPhase.questions.IndexOf(selectedQuestion) + 1;
        AddSection("Question " + index + " details");
        AddTextField(formContent, "Question", selectedQuestion.question,
            value => selectedQuestion.question = value, true);
        AddTextField(formContent, "Question description", selectedQuestion.description,
            value => selectedQuestion.description = value, true);
        AddTextField(formContent, "Scenario type (PushbackStartUp, ATCClearance, Taxi, Departure, Traffic, Relay, PositionReport, Turbulence, Distress)",
            selectedQuestion.scenarioType, value => selectedQuestion.scenarioType = value);
        if (!selectedQuestion.requiresATCInteraction)
        {
            AddTextField(formContent, "Expected answer", selectedQuestion.answer,
                value => selectedQuestion.answer = value, true);
        }
        CreateButton(formContent,
            selectedQuestion.requiresATCInteraction
                ? "ATC interactions: enabled"
                : "ATC interactions: disabled",
            () =>
            {
                selectedQuestion.requiresATCInteraction = !selectedQuestion.requiresATCInteraction;
                if (selectedQuestion.requiresATCInteraction)
                    selectedQuestion.answer = string.Empty;
                RebuildForm();
            }, Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(250, 42), selectedQuestion.requiresATCInteraction
                ? new Color(0.14f, 0.48f, 0.32f, 1f)
                : new Color(0.34f, 0.38f, 0.44f, 1f));
        CreateButton(formContent, "Manage interactions (" + selectedQuestion.interactions.Count + ")",
            () => OpenInteractions(selectedQuestion), Vector2.zero, Vector2.one,
            new Vector2(0, 0.5f), Vector2.zero, new Vector2(260, 42));
    }

    private void BuildInteractionsScreen()
    {
        int questionIndex = selectedPhase.questions.IndexOf(selectedQuestion) + 1;
        AddSection("Interactions for question " + questionIndex);
        AddInfoCard("This question has " + selectedQuestion.interactions.Count + " interaction(s).");
        CreateButton(formContent, "+ Add interaction", AddInteraction,
            Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(200, 44));
        for (int i = 0; i < selectedQuestion.interactions.Count; i++)
            BuildInteractionSummary(selectedQuestion.interactions[i], i);
    }

    private void BuildInteractionSummary(PaperInteractionJson interaction, int index)
    {
        GameObject card = CreateSectionCard(formContent, "Interaction " + (index + 1));
        string promptSummary = string.IsNullOrWhiteSpace(interaction.atcQuestion) && index == 0
            ? "Initial interaction (no ATC prompt)"
            : interaction.atcQuestion;
        AddInfoCard(promptSummary, card.transform);
        AddInfoCard("Expected pilot response: " + interaction.expectedAnswer, card.transform);
        CreateButton(card.transform, "Edit interaction",
            () => OpenInteraction(interaction), Vector2.zero, Vector2.one,
            new Vector2(0, 0.5f), Vector2.zero, new Vector2(190, 40));
        CreateButton(card.transform, "Remove interaction",
            () => RemoveInteraction(interaction), Vector2.zero, Vector2.one,
            new Vector2(0, 0.5f), Vector2.zero, new Vector2(200, 40),
            new Color(0.55f, 0.20f, 0.20f, 1f));
    }

    private void BuildInteractionScreen()
    {
        int index = selectedQuestion.interactions.IndexOf(selectedInteraction) + 1;
        AddSection("Interaction " + index + " details");
        string promptLabel = index == 1
            ? "ATC prompt (optional for the first interaction)"
            : "ATC prompt (required)";
        AddTextField(formContent, promptLabel, selectedInteraction.atcQuestion,
            value => selectedInteraction.atcQuestion = value, true);
        AddMediaPicker(formContent, "Choose ATC audio", false,
            () => selectedInteraction.atcAudioSourcePath,
            value => selectedInteraction.atcAudioSourcePath = value);
        AddTextField(formContent, "Expected pilot response", selectedInteraction.expectedAnswer,
            value => selectedInteraction.expectedAnswer = value, true);
        AddTextField(formContent, "ATC response to an incorrect answer",
            selectedInteraction.atcWrongAnswerResponse,
            value => selectedInteraction.atcWrongAnswerResponse = value, true);
        AddMediaPicker(formContent, "Choose incorrect-answer audio", false,
            () => selectedInteraction.atcWrongAnswerAudioSourcePath,
            value => selectedInteraction.atcWrongAnswerAudioSourcePath = value);
    }

    private void AddInfoCard(string message, Transform parent = null)
    {
        TMP_Text text = CreateText(parent == null ? formContent : parent,
            string.IsNullOrWhiteSpace(message) ? "(empty)" : message,
            16, FontStyles.Normal);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.color = new Color(0.36f, 0.40f, 0.45f, 1f);
        LayoutElement layout = text.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 28f;
        layout.preferredHeight = 40f;
    }

    private void OpenPhase(PaperPhaseJson phase)
    {
        selectedPhase = phase;
        selectedQuestion = phase.questions.Count > 0 ? phase.questions[0] : null;
        selectedInteraction = null;
        currentScreen = CmsScreen.Questions;
        RebuildForm();
    }

    private void OpenQuestion(PaperQuestionJson question)
    {
        selectedQuestion = question;
        currentScreen = CmsScreen.Question;
        RebuildForm();
    }

    private void OpenInteractions(PaperQuestionJson question)
    {
        selectedQuestion = question;
        currentScreen = CmsScreen.Interactions;
        RebuildForm();
    }

    private void OpenInteraction(PaperInteractionJson interaction)
    {
        selectedInteraction = interaction;
        currentScreen = CmsScreen.Interaction;
        RebuildForm();
    }

    private void GoBack()
    {
        if (!ValidateNumericFields())
            return;

        switch (currentScreen)
        {
            case CmsScreen.Aircraft: currentScreen = CmsScreen.Paper; break;
            case CmsScreen.Frequencies: currentScreen = CmsScreen.Aircraft; break;
            case CmsScreen.Metar: currentScreen = CmsScreen.Frequencies; break;
            case CmsScreen.Phases: currentScreen = CmsScreen.Metar; break;
            case CmsScreen.Questions: currentScreen = CmsScreen.Phases; break;
            case CmsScreen.Question: currentScreen = CmsScreen.Questions; break;
            case CmsScreen.Interactions: currentScreen = CmsScreen.Question; break;
            case CmsScreen.Interaction: currentScreen = CmsScreen.Interactions; break;
            default: return;
        }
        RebuildForm();
    }

    private void GoNext()
    {
        if (!ValidateNumericFields())
            return;

        switch (currentScreen)
        {
            case CmsScreen.Paper: currentScreen = CmsScreen.Aircraft; break;
            case CmsScreen.Aircraft: currentScreen = CmsScreen.Frequencies; break;
            case CmsScreen.Frequencies: currentScreen = CmsScreen.Metar; break;
            case CmsScreen.Metar:
                if (draft.phases.Count == 0)
                    AddPhase();
                selectedPhase = selectedPhase ?? draft.phases[0];
                currentScreen = CmsScreen.Phases;
                break;
            case CmsScreen.Phases:
                if (selectedPhase == null) return;
                currentScreen = CmsScreen.Questions;
                break;
            case CmsScreen.Questions:
                if (selectedQuestion == null) return;
                currentScreen = CmsScreen.Question;
                break;
            case CmsScreen.Question:
                currentScreen = selectedQuestion.requiresATCInteraction
                    ? CmsScreen.Interactions : CmsScreen.Questions;
                break;
            case CmsScreen.Interactions: currentScreen = CmsScreen.Phases; break;
            case CmsScreen.Interaction: currentScreen = CmsScreen.Interactions; break;
        }
        RebuildForm();
    }

    private void UpdateProgress()
    {
        int questionCount = 0;
        int interactionCount = 0;
        foreach (PaperPhaseJson phase in draft.phases)
        {
            questionCount += phase.questions.Count;
            foreach (PaperQuestionJson question in phase.questions)
                interactionCount += question.interactions.Count;
        }

        string screenName;
        switch (currentScreen)
        {
            case CmsScreen.Paper: screenName = "Paper"; break;
            case CmsScreen.Aircraft: screenName = "Aircraft"; break;
            case CmsScreen.Frequencies: screenName = "Frequencies"; break;
            case CmsScreen.Metar: screenName = "METAR"; break;
            case CmsScreen.Phases: screenName = "Phases"; break;
            case CmsScreen.Questions: screenName = "Questions"; break;
            case CmsScreen.Question: screenName = "Question details"; break;
            case CmsScreen.Interactions: screenName = "Interactions"; break;
            default: screenName = "Interaction details"; break;
        }
        if (currentScreen == CmsScreen.Questions || currentScreen == CmsScreen.Question ||
            currentScreen == CmsScreen.Interactions || currentScreen == CmsScreen.Interaction)
            screenName += " • " + selectedPhase.flightPhase;
        if (selectedPhase != null && selectedQuestion != null &&
            (currentScreen == CmsScreen.Question || currentScreen == CmsScreen.Interactions ||
             currentScreen == CmsScreen.Interaction))
            screenName += " • Question " + (selectedPhase.questions.IndexOf(selectedQuestion) + 1);

        progressText.text = screenName + "    |    Phases " + draft.phases.Count +
            " • Questions " + questionCount + " • Interactions " + interactionCount;
    }

    private void UpdateNavigation()
    {
        backButton.interactable = currentScreen != CmsScreen.Paper;
        string nextLabel = "Continue";
        bool canContinue = true;
        switch (currentScreen)
        {
            case CmsScreen.Paper: nextLabel = "Aircraft →"; break;
            case CmsScreen.Aircraft: nextLabel = "Frequencies →"; break;
            case CmsScreen.Frequencies: nextLabel = "METAR →"; break;
            case CmsScreen.Metar: nextLabel = "Phases →"; break;
            case CmsScreen.Phases:
                nextLabel = "Questions →";
                canContinue = selectedPhase != null;
                break;
            case CmsScreen.Questions:
                nextLabel = "Edit question →";
                canContinue = selectedQuestion != null;
                break;
            case CmsScreen.Question:
                nextLabel = selectedQuestion.requiresATCInteraction
                    ? "Interactions →" : "Questions →";
                break;
            case CmsScreen.Interactions: nextLabel = "Phases →"; break;
            case CmsScreen.Interaction: nextLabel = "Interactions →"; break;
        }
        TMP_Text label = nextButton.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = nextLabel;
        nextButton.interactable = canContinue;
    }

    private void AddFrequencyFields(PaperFrequencyJson frequency, string prefix)
    {
        AddFloatField(formContent, prefix + " SMC", frequency.smc, value => frequency.smc = value);
        AddFloatField(formContent, prefix + " Tower", frequency.tower, value => frequency.tower = value);
        AddFloatField(formContent, prefix + " Approach", frequency.approach,
            value => frequency.approach = value);
        AddFloatField(formContent, prefix + " Area", frequency.area, value => frequency.area = value);
        AddFloatField(formContent, prefix + " Other", frequency.other, value => frequency.other = value);
    }

    private void AddPhase()
    {
        PaperPhaseJson phase = new PaperPhaseJson
        {
            flightPhase = "General",
            questions = new List<PaperQuestionJson>()
        };
        draft.phases.Add(phase);
        selectedPhase = phase;
        currentScreen = CmsScreen.Phases;
        RebuildForm();
    }

    private void RemovePhase(PaperPhaseJson phase)
    {
        draft.phases.Remove(phase);
        if (selectedPhase == phase)
        {
            selectedPhase = draft.phases.Count > 0 ? draft.phases[0] : null;
            selectedQuestion = null;
            selectedInteraction = null;
        }
        RebuildForm();
    }

    private void AddQuestion()
    {
        PaperQuestionJson question = new PaperQuestionJson
        {
            scenarioType = "PushbackStartUp",
            interactions = new List<PaperInteractionJson>()
        };
        selectedPhase.questions.Add(question);
        selectedQuestion = question;
        currentScreen = CmsScreen.Question;
        RebuildForm();
    }

    private void RemoveQuestion(PaperQuestionJson question)
    {
        selectedPhase.questions.Remove(question);
        if (selectedQuestion == question)
            selectedQuestion = selectedPhase.questions.Count > 0
                ? selectedPhase.questions[0] : null;
        if (selectedInteraction != null &&
            (selectedQuestion == null || !selectedQuestion.interactions.Contains(selectedInteraction)))
            selectedInteraction = null;
        RebuildForm();
    }

    private void AddInteraction()
    {
        selectedQuestion.requiresATCInteraction = true;
        selectedQuestion.answer = string.Empty;
        PaperInteractionJson interaction = new PaperInteractionJson();
        selectedQuestion.interactions.Add(interaction);
        selectedInteraction = interaction;
        currentScreen = CmsScreen.Interaction;
        RebuildForm();
    }

    private void RemoveInteraction(PaperInteractionJson interaction)
    {
        selectedQuestion.interactions.Remove(interaction);
        if (selectedInteraction == interaction)
            selectedInteraction = null;
        RebuildForm();
    }

    private void AddMediaPicker(
        Transform parent,
        string label,
        bool image,
        Func<string> getPath,
        Action<string> setPath)
    {
        TMP_Text status = CreateText(parent, label + ": no file selected", 17, FontStyles.Normal);
        status.gameObject.AddComponent<LayoutElement>().preferredHeight = 28;
        CreateButton(parent, label, () =>
        {
            try
            {
                string path;
                bool selected = image
                    ? RTRWindowsFilePicker.TryPickImage(out path)
                    : RTRWindowsFilePicker.TryPickAudio(out path);
                if (!selected)
                {
                    status.text = label + ": no new file selected";
                    return;
                }
                setPath(path);
                status.text = label + ": " + System.IO.Path.GetFileName(path);
            }
            catch (Exception exception)
            {
                status.text = label + ": file picker failed";
                Debug.LogError("Could not select " + label + ": " + exception.Message, this);
            }
        }, Vector2.zero, Vector2.one, new Vector2(0, 0.5f), Vector2.zero,
            new Vector2(245, 42));

        string selectedPath = getPath();
        if (!string.IsNullOrEmpty(selectedPath))
        {
            status.text = label + ": " + System.IO.Path.GetFileName(selectedPath);
        }
    }

    private void SavePaper()
    {
        if (!ValidateNumericFields())
            return;

        string error;
        string path = string.IsNullOrEmpty(editingPaperPath)
            ? RTRPaperFileStore.SaveNewPaper(draft, out error)
            : RTRPaperFileStore.UpdatePaper(draft, editingPaperPath, out error);
        if (string.IsNullOrEmpty(path))
        {
            statusText.text = error;
            return;
        }

        string savedTitle = draft.title;
        CloseCms();
        paperSelectionMenu.RefreshPaperCatalog();
        Debug.Log("Saved local RTR paper '" + savedTitle + "' to " + path, this);
    }

    private bool ValidateNumericFields()
    {
        for (int i = 0; i < numericFields.Count; i++)
        {
            if (!numericValidators[i]())
            {
                statusText.text = "Enter a valid number in: " + numericLabels[i];
                return false;
            }
        }
        return true;
    }

    private static RTRPaperJson CreateEmptyPaper()
    {
        RTRPaperJson paper = new RTRPaperJson
        {
            title = "New RTR Paper",
            phases = new List<PaperPhaseJson>()
        };
        paper.phases.Add(new PaperPhaseJson
        {
            flightPhase = "General",
            questions = new List<PaperQuestionJson>()
        });
        return paper;
    }

    private void AddSection(string title)
    {
        TMP_Text label = CreateText(formContent, title, 23, FontStyles.Bold);
        label.gameObject.AddComponent<LayoutElement>().preferredHeight = 36;
    }

    private TMP_InputField AddTextField(
        Transform parent,
        string label,
        string initialValue,
        Action<string> onChanged,
        bool multiline = false)
    {
        TMP_Text caption = CreateText(parent, label, 16, FontStyles.Normal);
        caption.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;

        GameObject inputObject = CreateUiObject("Input - " + label, parent);
        Image image = inputObject.AddComponent<Image>();
        image.color = ControlColor;
        TMP_InputField input = inputObject.AddComponent<TMP_InputField>();
        input.lineType = multiline
            ? TMP_InputField.LineType.MultiLineNewline
            : TMP_InputField.LineType.SingleLine;
        input.textViewport = inputObject.GetComponent<RectTransform>();
        input.targetGraphic = image;
        Outline inputOutline = inputObject.AddComponent<Outline>();
        inputOutline.effectColor = FieldBorderColor;
        inputOutline.effectDistance = new Vector2(1f, -1f);
        input.onSelect.AddListener(_ => inputOutline.effectColor = FocusBorderColor);
        input.onDeselect.AddListener(_ => inputOutline.effectColor = FieldBorderColor);

        GameObject textObject = CreateUiObject("Text", inputObject.transform);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10, 6);
        textRect.offsetMax = new Vector2(-10, -6);
        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        ConfigureText(text, 18, FontStyles.Normal);
        text.color = TextColor;
        text.textWrappingMode = TextWrappingModes.Normal;
        input.textComponent = text;
        input.text = initialValue ?? string.Empty;
        input.onValueChanged.AddListener(value => onChanged?.Invoke(value));

        LayoutElement layout = inputObject.AddComponent<LayoutElement>();
        layout.preferredHeight = multiline ? 92 : 42;
        layout.minHeight = layout.preferredHeight;
        return input;
    }

    private void AddDropdownField(
        Transform parent,
        string label,
        string currentValue,
        string[] options,
        Action<string> onChanged)
    {
        TMP_Text caption = CreateText(parent, label, 16, FontStyles.Normal);
        caption.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;

        GameObject dropdownObject = CreateUiObject("Dropdown - " + label, parent);
        Image background = dropdownObject.AddComponent<Image>();
        background.color = ControlColor;
        TMP_Dropdown dropdown = dropdownObject.AddComponent<TMP_Dropdown>();
        dropdown.targetGraphic = background;
        Outline dropdownOutline = dropdownObject.AddComponent<Outline>();
        dropdownOutline.effectColor = FieldBorderColor;
        dropdownOutline.effectDistance = new Vector2(1f, -1f);

        TMP_Text captionText = CreateText(dropdownObject.transform, "", 18, FontStyles.Normal);
        captionText.alignment = TextAlignmentOptions.Left;
        Stretch(captionText.rectTransform, new Vector2(12, 4), new Vector2(-28, -4));
        dropdown.captionText = captionText;

        TMP_Text arrow = CreateText(dropdownObject.transform, "▼", 14, FontStyles.Bold);
        arrow.alignment = TextAlignmentOptions.Center;
        RectTransform arrowRect = arrow.rectTransform;
        arrowRect.anchorMin = new Vector2(1f, 0f);
        arrowRect.anchorMax = Vector2.one;
        arrowRect.pivot = new Vector2(1f, 0.5f);
        arrowRect.sizeDelta = new Vector2(30f, 0f);
        arrowRect.anchoredPosition = Vector2.zero;

        GameObject templateObject = CreateUiObject("Template", dropdownObject.transform);
        RectTransform templateRect = templateObject.GetComponent<RectTransform>();
        templateRect.anchorMin = new Vector2(0f, 0f);
        templateRect.anchorMax = new Vector2(1f, 0f);
        templateRect.pivot = new Vector2(0.5f, 1f);
        templateRect.anchoredPosition = Vector2.zero;
        templateRect.sizeDelta = new Vector2(0f, Mathf.Min(options.Length, 5) * 38f + 8f);
        Image templateImage = templateObject.AddComponent<Image>();
        templateImage.color = PanelColor;
        ScrollRect dropdownScroll = templateObject.AddComponent<ScrollRect>();
        dropdownScroll.horizontal = false;
        dropdownScroll.vertical = true;
        dropdownScroll.movementType = ScrollRect.MovementType.Clamped;

        GameObject viewport = CreateUiObject("Viewport", templateObject.transform);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        Stretch(viewportRect, Vector2.zero, Vector2.zero);
        Image viewportImage = viewport.AddComponent<Image>();
        viewportImage.color = Color.white;
        viewport.AddComponent<RectMask2D>();
        dropdownScroll.viewport = viewportRect;

        GameObject content = CreateUiObject("Content", viewport.transform);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = Vector2.one;
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = Vector2.zero;
        VerticalLayoutGroup contentLayout = content.AddComponent<VerticalLayoutGroup>();
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        ToggleGroup optionToggleGroup = content.AddComponent<ToggleGroup>();
        optionToggleGroup.allowSwitchOff = false;
        ContentSizeFitter contentFitter = content.AddComponent<ContentSizeFitter>();
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        dropdownScroll.content = contentRect;

        GameObject itemObject = CreateUiObject("Item", content.transform);
        Image itemImage = itemObject.AddComponent<Image>();
        itemImage.color = ControlColor;
        Toggle itemToggle = itemObject.AddComponent<Toggle>();
        itemToggle.targetGraphic = itemImage;
        itemToggle.group = optionToggleGroup;
        itemToggle.navigation = new Navigation { mode = Navigation.Mode.None };
        GameObject checkmarkObject = CreateUiObject("Item Checkmark", itemObject.transform);
        RectTransform checkmarkRect = checkmarkObject.GetComponent<RectTransform>();
        checkmarkRect.anchorMin = new Vector2(0f, 0.5f);
        checkmarkRect.anchorMax = new Vector2(0f, 0.5f);
        checkmarkRect.pivot = new Vector2(0f, 0.5f);
        checkmarkRect.anchoredPosition = new Vector2(8f, 0f);
        checkmarkRect.sizeDelta = new Vector2(18f, 18f);
        Image checkmark = checkmarkObject.AddComponent<Image>();
        checkmark.color = Color.white;
        itemToggle.graphic = checkmark;
        TMP_Text itemText = CreateText(itemObject.transform, "", 17, FontStyles.Normal);
        Stretch(itemText.rectTransform, new Vector2(34f, 2f), new Vector2(-8f, -2f));
        itemText.alignment = TextAlignmentOptions.Left;
        dropdown.itemText = itemText;
        dropdown.itemImage = itemImage;
        itemObject.AddComponent<LayoutElement>().preferredHeight = 38f;
        dropdown.template = templateRect;
        templateObject.SetActive(false);

        dropdown.options = new List<TMP_Dropdown.OptionData>();
        for (int i = 0; i < options.Length; i++)
            dropdown.options.Add(new TMP_Dropdown.OptionData(options[i]));
        int selectedIndex = Array.IndexOf(options, currentValue);
        dropdown.value = selectedIndex >= 0 ? selectedIndex : 0;
        dropdown.RefreshShownValue();
        dropdown.onValueChanged.AddListener(index =>
        {
            if (index >= 0 && index < options.Length)
                onChanged?.Invoke(options[index]);
        });

        LayoutElement layout = dropdownObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 42f;
        layout.minHeight = 42f;
    }

    private void AddFloatField(Transform parent, string label, float initialValue, Action<float> onChanged)
    {
        TMP_InputField field = AddTextField(
            parent,
            label,
            initialValue.ToString(CultureInfo.InvariantCulture),
            value =>
            {
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture,
                        out float parsed))
                    onChanged(parsed);
            });
        numericFields.Add(field);
        numericLabels.Add(label);
        numericValidators.Add(() => float.TryParse(
            field.text,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out _));
    }

    private void AddIntegerField(Transform parent, string label, int initialValue, Action<int> onChanged)
    {
        TMP_InputField field = AddTextField(
            parent,
            label,
            initialValue.ToString(CultureInfo.InvariantCulture),
            value =>
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture,
                        out int parsed))
                    onChanged(parsed);
            });
        numericFields.Add(field);
        numericLabels.Add(label);
        numericValidators.Add(() => int.TryParse(
            field.text,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out _));
    }

    private GameObject CreateSectionCard(Transform parent, string title)
    {
        GameObject card = CreateUiObject(title, parent);
        Image image = card.AddComponent<Image>();
        image.color = new Color(0.91f, 0.93f, 0.95f, 1f);
        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(0.72f, 0.76f, 0.80f, 1f);
        outline.effectDistance = new Vector2(1f, -1f);
        VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 10, 12);
        layout.spacing = 6;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        card.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        TMP_Text header = CreateText(card.transform, title, 19, FontStyles.Bold);
        header.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
        return card;
    }

    private Button CreateButton(
        Transform parent,
        string label,
        Action action,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 size,
        Color? color = null)
    {
        GameObject buttonObject = CreateUiObject(label, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        Image image = buttonObject.AddComponent<Image>();
        image.color = color ?? ButtonColor;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action?.Invoke());

        TMP_Text text = CreateText(buttonObject.transform, label, 17, FontStyles.Bold);
        text.color = label.StartsWith("Remove ", StringComparison.Ordinal)
            ? Color.white
            : color.HasValue ? TextColor : Color.white;
        text.alignment = TextAlignmentOptions.Center;
        Stretch(text.rectTransform, new Vector2(8, 3), new Vector2(-8, -3));

        LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
        layout.preferredWidth = size.x;
        layout.preferredHeight = size.y;
        layout.minHeight = size.y;
        return button;
    }

    private static GameObject CreateUiObject(string objectName, Transform parent)
    {
        GameObject result = new GameObject(objectName, typeof(RectTransform));
        result.transform.SetParent(parent, false);
        return result;
    }

    private static TMP_Text CreateText(Transform parent, string value, float size, FontStyles style)
    {
        GameObject textObject = CreateUiObject("Text", parent);
        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        ConfigureText(text, size, style);
        text.text = value;
        text.color = TextColor;
        return text;
    }

    private static void ConfigureText(TMP_Text text, float size, FontStyles style)
    {
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = TextColor;
        text.raycastTarget = false;
    }

    private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}

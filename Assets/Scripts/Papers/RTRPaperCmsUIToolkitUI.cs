using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class RTRPaperCmsUIToolkitUI : MonoBehaviour
{
    private enum CmsScreen
    {
        Paper, Aircraft, Frequencies, Metar, Phases, Questions,
        Question, Interactions, Interaction
    }

    private static readonly string[] PhaseChoices =
        { "General", "PreDeparture", "EnRoute", "Arrival" };
    private static readonly string[] ScenarioChoices =
    {
        "PushbackStartUp", "ATCClearance", "Taxi", "Departure", "Traffic",
        "Relay", "PositionReport", "Turbulence", "Distress"
    };

    private RTRPaperSelectionMenu selectionMenu;
    private GameObject uiHost;
    private UIDocument document;
    private PanelSettings runtimePanelSettings;
    private VisualElement overlay;
    private VisualElement content;
    private Label title;
    private Label progress;
    private Label status;
    private Button backButton;
    private Button nextButton;
    private Button saveButton;
    private Button openButton;
    private RTRPaperJson draft;
    private string editingPaperPath;
    private CmsScreen screen;
    private PaperPhaseJson selectedPhase;
    private PaperQuestionJson selectedQuestion;
    private PaperInteractionJson selectedInteraction;

    public void Initialize(RTRPaperSelectionMenu menu)
    {
        if (selectionMenu != null)
            return;
        selectionMenu = menu;

        VisualTreeAsset tree = Resources.Load<VisualTreeAsset>("UI/RTRPaperCms");
        StyleSheet styleSheet = Resources.Load<StyleSheet>("UI/RTRPaperCms");
        ThemeStyleSheet theme = Resources.Load<ThemeStyleSheet>("UI/RTRPaperCmsTheme");
        if (tree == null || styleSheet == null || theme == null)
        {
            Debug.LogError("RTR Paper CMS UI Toolkit UXML or USS asset is missing.", this);
            return;
        }

        runtimePanelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        runtimePanelSettings.name = "RTR Paper CMS Runtime Panel";
        runtimePanelSettings.renderMode = PanelRenderMode.ScreenSpaceOverlay;
        runtimePanelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        runtimePanelSettings.referenceResolution = new Vector2Int(1920, 1080);
        runtimePanelSettings.match = 0.5f;
        runtimePanelSettings.sortingOrder = 100;
        runtimePanelSettings.clearColor = false;
        runtimePanelSettings.themeStyleSheet = theme;

        uiHost = new GameObject("RTR Paper CMS UI Toolkit");
        uiHost.SetActive(false);
        document = uiHost.AddComponent<UIDocument>();
        document.panelSettings = runtimePanelSettings;
        document.visualTreeAsset = tree;
        uiHost.SetActive(true);

        VisualElement root = document.rootVisualElement;
        root.styleSheets.Add(styleSheet);
        overlay = root.Q<VisualElement>("cms-overlay");
        VisualElement backdrop = root.Q<VisualElement>(className: "cms-backdrop");
        VisualElement dialog = root.Q<VisualElement>("cms-dialog");
        VisualElement badge = root.Q<VisualElement>(className: "cms-check-badge");
        title = root.Q<Label>("cms-title");
        progress = root.Q<Label>("cms-progress");
        status = root.Q<Label>("cms-status");
        VisualElement contentHost = root.Q<VisualElement>("cms-content");
        ScrollView formScroll = new ScrollView(ScrollViewMode.Vertical);
        formScroll.AddToClassList("cms-scroll");
        contentHost.Add(formScroll);
        content = formScroll;
        backButton = root.Q<Button>("cms-back");
        nextButton = root.Q<Button>("cms-next");
        saveButton = root.Q<Button>("cms-save");

        // Keep the modal geometry stable even if a platform-specific USS rule
        // or theme omits a layout declaration.
        overlay.style.position = Position.Absolute;
        overlay.style.left = 0;
        overlay.style.right = 0;
        overlay.style.top = 0;
        overlay.style.bottom = 0;
        overlay.style.alignItems = Align.Center;
        overlay.style.justifyContent = Justify.Center;
        overlay.style.paddingLeft = 24;
        overlay.style.paddingRight = 24;
        overlay.style.paddingTop = 24;
        overlay.style.paddingBottom = 24;
        root.style.flexGrow = 1;
        badge.style.alignSelf = Align.Center;
        badge.style.width = 42;
        badge.style.height = 42;
        badge.style.borderTopLeftRadius = 21;
        badge.style.borderTopRightRadius = 21;
        badge.style.borderBottomLeftRadius = 21;
        badge.style.borderBottomRightRadius = 21;
        badge.style.backgroundColor = new Color(0.15f, 0.67f, 0.50f);
        badge.style.alignItems = Align.Center;
        badge.style.justifyContent = Justify.Center;
        backdrop.style.position = Position.Absolute;
        backdrop.style.left = 0;
        backdrop.style.right = 0;
        backdrop.style.top = 0;
        backdrop.style.bottom = 0;
        backdrop.style.backgroundColor = new Color(0.04f, 0.07f, 0.11f, 0.68f);
        dialog.style.position = Position.Relative;
        dialog.style.width = new Length(92, LengthUnit.Percent);
        dialog.style.maxWidth = new Length(1060, LengthUnit.Pixel);
        dialog.style.height = new Length(92, LengthUnit.Percent);
        dialog.style.maxHeight = new Length(920, LengthUnit.Pixel);
        dialog.style.minHeight = new Length(460, LengthUnit.Pixel);
        dialog.style.backgroundColor = Color.white;
        dialog.style.borderTopLeftRadius = 8;
        dialog.style.borderTopRightRadius = 8;
        dialog.style.borderBottomLeftRadius = 8;
        dialog.style.borderBottomRightRadius = 8;
        dialog.style.paddingLeft = 32;
        dialog.style.paddingRight = 32;
        dialog.style.paddingTop = 20;
        dialog.style.paddingBottom = 24;
        dialog.style.flexDirection = FlexDirection.Column;
        title.style.fontSize = 27;
        title.style.color = new Color(0.11f, 0.14f, 0.18f);
        Label checkMark = root.Q<Label>(className: "cms-check-mark");
        checkMark.style.color = Color.white;
        checkMark.style.fontSize = 25;
        checkMark.style.unityTextAlign = TextAnchor.MiddleCenter;
        progress.style.color = new Color(0.37f, 0.41f, 0.46f);
        contentHost.style.flexGrow = 1;
        contentHost.style.minHeight = 0;
        formScroll.style.flexGrow = 1;
        formScroll.style.minHeight = 0;
        status.style.color = new Color(0.59f, 0.36f, 0.08f);

        VisualElement footer = root.Q<VisualElement>(className: "cms-footer");
        footer.style.flexDirection = FlexDirection.Row;
        footer.style.alignItems = Align.Center;
        footer.style.flexShrink = 0;
        root.Q<VisualElement>(className: "cms-footer-spacer").style.flexGrow = 1;
        StyleButtons(backButton, nextButton, saveButton,
            root.Q<Button>("cms-cancel"));
        saveButton.style.backgroundColor = new Color(0.18f, 0.52f, 0.72f);
        saveButton.style.color = Color.white;
        root.Q<Button>("cms-cancel").clicked += CloseCms;
        backButton.clicked += GoBack;
        nextButton.clicked += GoNext;
        saveButton.clicked += SavePaper;

        openButton = new Button(OpenCms) { text = "Create Paper" };
        openButton.AddToClassList("cms-button");
        openButton.AddToClassList("cms-button-primary");
        StyleButtons(openButton);
        openButton.style.backgroundColor = new Color(0.18f, 0.52f, 0.72f);
        openButton.style.color = Color.white;
        openButton.style.position = Position.Absolute;
        openButton.style.right = 24;
        openButton.style.top = 20;
        root.Add(openButton);

        overlay.style.display = DisplayStyle.None;
    }

    public void OpenForUpdate(string paperPath)
    {
        if (!RTRPaperFileStore.TryRead(paperPath, out RTRPaperJson savedPaper,
                out string error))
        {
            Debug.LogError("Could not open paper for update: " + error, this);
            return;
        }

        draft = JsonUtility.FromJson<RTRPaperJson>(JsonUtility.ToJson(savedPaper));
        editingPaperPath = paperPath;
        selectedPhase = null;
        selectedQuestion = null;
        selectedInteraction = null;
        foreach (PaperPhaseJson phase in draft.phases)
        {
            phase.mapSourcePath = RTRPaperFileStore.ResolveMediaPath(paperPath, phase.mapFile);
            foreach (PaperQuestionJson question in phase.questions)
            foreach (PaperInteractionJson interaction in question.interactions)
            {
                interaction.atcAudioSourcePath = RTRPaperFileStore.ResolveMediaPath(
                    paperPath, interaction.atcAudioFile);
                interaction.atcWrongAnswerAudioSourcePath =
                    RTRPaperFileStore.ResolveMediaPath(paperPath,
                        interaction.atcWrongAnswerAudioFile);
            }
        }
        OpenEditor("Update RTR paper", "Update paper");
    }

    private void OpenCms()
    {
        draft = new RTRPaperJson
        {
            title = "New RTR Paper",
            phases = new List<PaperPhaseJson>
            {
                new PaperPhaseJson { flightPhase = "General", questions = new List<PaperQuestionJson>() }
            }
        };
        editingPaperPath = null;
        selectedPhase = draft.phases[0];
        selectedQuestion = null;
        selectedInteraction = null;
        OpenEditor("Create an RTR paper", "Save paper");
    }

    private void OpenEditor(string heading, string saveLabel)
    {
        if (overlay == null)
            return;
        title.text = heading;
        saveButton.text = saveLabel;
        status.text = string.Empty;
        screen = CmsScreen.Paper;
        openButton.style.display = DisplayStyle.None;
        overlay.style.display = DisplayStyle.Flex;
        RenderScreen();
    }

    private void CloseCms()
    {
        if (overlay != null)
            overlay.style.display = DisplayStyle.None;
        if (openButton != null)
            openButton.style.display = DisplayStyle.Flex;
    }

    private void RenderScreen()
    {
        content.Clear();
        switch (screen)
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
        VisualElement fields = AddSection("Paper");
        AddTextField(fields, "Paper title", draft.title, value => draft.title = value, true);
        AddHelp(fields, "Use Continue to move through aircraft, frequency, and METAR details.");
    }

    private void BuildAircraftScreen()
    {
        PaperAircraftJson a = draft.aircraftInformation;
        VisualElement fields = AddSection("Aircraft information");
        AddTextField(fields, "Callsign", a.callSign, value => a.callSign = value);
        AddTextField(fields, "Aircraft type", a.type, value => a.type = value);
        AddTextField(fields, "Operator", a.operatorName, value => a.operatorName = value);
        AddTextField(fields, "Registration", a.registration, value => a.registration = value);
        AddTextField(fields, "Departure", a.departure, value => a.departure = value);
        AddTextField(fields, "Destination", a.destination, value => a.destination = value);
        AddTextField(fields, "Route", a.route, value => a.route = value);
        AddTextField(fields, "Level", a.level, value => a.level = value);
        AddTextField(fields, "Flight rules", a.flightRules, value => a.flightRules = value);
        AddIntegerField(fields, "Squawk", a.squawk, value => a.squawk = value);
        AddTextField(fields, "Other aircraft information", a.otherInfo,
            value => a.otherInfo = value, true);
    }

    private void BuildFrequencyScreen()
    {
        AddFrequencyFields(AddSection("Base frequencies (MHz)"), draft.baseFrequency, "Base");
        AddFrequencyFields(AddSection("Destination frequencies (MHz)"),
            draft.destinationFrequency, "Destination");
    }

    private void BuildMetarScreen()
    {
        PaperMetarJson m = draft.metarInformation;
        VisualElement fields = AddSection("METAR information");
        AddTextField(fields, "Station", m.station, value => m.station = value);
        AddTextField(fields, "Time", m.time, value => m.time = value);
        AddTextField(fields, "Wind", m.wind, value => m.wind = value);
        AddTextField(fields, "Visibility", m.visibility, value => m.visibility = value);
        AddFloatField(fields, "Temperature", m.temperature, value => m.temperature = value);
        AddFloatField(fields, "Dewpoint", m.dewpoint, value => m.dewpoint = value);
        AddFloatField(fields, "QNH", m.qnh, value => m.qnh = value);
        AddTextField(fields, "Weather", m.weather, value => m.weather = value);
        AddTextField(fields, "Trend", m.trend, value => m.trend = value);
        AddTextField(fields, "Other METAR information", m.otherInfo,
            value => m.otherInfo = value, true);
    }

    private void BuildPhasesScreen()
    {
        VisualElement fields = AddSection("Phases");
        AddHelp(fields, "Each phase has its own map and question list.");
        AddAction(fields, "+ Add phase", AddPhase);
        for (int i = 0; i < draft.phases.Count; i++)
            BuildPhaseCard(fields, draft.phases[i], i);
    }

    private void BuildPhaseCard(VisualElement parent, PaperPhaseJson phase, int index)
    {
        VisualElement card = NewCard(parent, "Phase " + (index + 1));
        AddDropdownField(card, "Flight phase", phase.flightPhase, PhaseChoices,
            value => phase.flightPhase = value);
        AddHelp(card, "Questions: " + phase.questions.Count + "  •  Map: " +
            (string.IsNullOrEmpty(phase.mapSourcePath) ? "Not selected" : Path.GetFileName(phase.mapSourcePath)));
        AddMediaPicker(card, "Choose map image", true, () => phase.mapSourcePath,
            value => phase.mapSourcePath = value);
        VisualElement actions = AddActionsRow(card);
        AddAction(actions, "Open questions (" + phase.questions.Count + ")",
            () => OpenPhase(phase));
        AddAction(actions, "Remove phase", () => RemovePhase(phase), true);
    }

    private void BuildQuestionsScreen()
    {
        VisualElement fields = AddSection("Questions — " + selectedPhase.flightPhase);
        AddHelp(fields, "Questions in this phase: " + selectedPhase.questions.Count);
        AddAction(fields, "+ Add question", AddQuestion);
        for (int i = 0; i < selectedPhase.questions.Count; i++)
            BuildQuestionCard(fields, selectedPhase.questions[i], i);
    }

    private void BuildQuestionCard(VisualElement parent, PaperQuestionJson question, int index)
    {
        VisualElement card = NewCard(parent, "Question " + (index + 1));
        AddHelp(card, question.question);
        AddHelp(card, "Scenario: " + question.scenarioType + "  •  Interactions: " +
            question.interactions.Count);
        VisualElement actions = AddActionsRow(card);
        AddAction(actions, "Edit question", () => OpenQuestion(question));
        AddAction(actions, "Manage interactions (" + question.interactions.Count + ")",
            () => OpenInteractions(question));
        AddAction(actions, "Remove question", () => RemoveQuestion(question), true);
    }

    private void BuildQuestionScreen()
    {
        VisualElement fields = AddSection("Question " +
            (selectedPhase.questions.IndexOf(selectedQuestion) + 1) + " details");
        AddTextField(fields, "Question", selectedQuestion.question,
            value => selectedQuestion.question = value, true);
        AddTextField(fields, "Question description", selectedQuestion.description,
            value => selectedQuestion.description = value, true);
        AddDropdownField(fields, "Scenario type", selectedQuestion.scenarioType,
            ScenarioChoices, value => selectedQuestion.scenarioType = value);
        if (!selectedQuestion.requiresATCInteraction)
            AddTextField(fields, "Expected answer", selectedQuestion.answer,
                value => selectedQuestion.answer = value, true);
        Toggle interactionToggle = new Toggle("This question uses ATC interactions")
        {
            value = selectedQuestion.requiresATCInteraction
        };
        interactionToggle.AddToClassList("cms-toggle");
        interactionToggle.RegisterValueChangedCallback(evt =>
        {
            selectedQuestion.requiresATCInteraction = evt.newValue;
            if (evt.newValue)
                selectedQuestion.answer = string.Empty;
            RenderScreen();
        });
        fields.Add(interactionToggle);
        AddAction(fields, "Manage interactions (" + selectedQuestion.interactions.Count + ")",
            () => OpenInteractions(selectedQuestion));
    }

    private void BuildInteractionsScreen()
    {
        VisualElement fields = AddSection("Interactions for question " +
            (selectedPhase.questions.IndexOf(selectedQuestion) + 1));
        AddHelp(fields, "Interactions in this question: " + selectedQuestion.interactions.Count);
        AddAction(fields, "+ Add interaction", AddInteraction);
        for (int i = 0; i < selectedQuestion.interactions.Count; i++)
        {
            PaperInteractionJson interaction = selectedQuestion.interactions[i];
            VisualElement card = NewCard(fields, "Interaction " + (i + 1));
            AddHelp(card, string.IsNullOrWhiteSpace(interaction.atcQuestion) && i == 0
                ? "Initial interaction (no ATC prompt)" : interaction.atcQuestion);
            AddHelp(card, "Expected pilot response: " + interaction.expectedAnswer);
            VisualElement actions = AddActionsRow(card);
            AddAction(actions, "Edit interaction", () => OpenInteraction(interaction));
            AddAction(actions, "Remove interaction", () => RemoveInteraction(interaction), true);
        }
    }

    private void BuildInteractionScreen()
    {
        int index = selectedQuestion.interactions.IndexOf(selectedInteraction) + 1;
        VisualElement fields = AddSection("Interaction " + index + " details");
        AddTextField(fields, index == 1
                ? "ATC prompt (optional for the first interaction)" : "ATC prompt (required)",
            selectedInteraction.atcQuestion, value => selectedInteraction.atcQuestion = value, true);
        AddMediaPicker(fields, "Choose ATC audio", false,
            () => selectedInteraction.atcAudioSourcePath,
            value => selectedInteraction.atcAudioSourcePath = value);
        AddTextField(fields, "Expected pilot response", selectedInteraction.expectedAnswer,
            value => selectedInteraction.expectedAnswer = value, true);
        AddTextField(fields, "ATC response to an incorrect answer",
            selectedInteraction.atcWrongAnswerResponse,
            value => selectedInteraction.atcWrongAnswerResponse = value, true);
        AddMediaPicker(fields, "Choose incorrect-answer audio", false,
            () => selectedInteraction.atcWrongAnswerAudioSourcePath,
            value => selectedInteraction.atcWrongAnswerAudioSourcePath = value);
    }

    private void AddFrequencyFields(VisualElement parent, PaperFrequencyJson data, string prefix)
    {
        AddFloatField(parent, prefix + " SMC", data.smc, value => data.smc = value);
        AddFloatField(parent, prefix + " Tower", data.tower, value => data.tower = value);
        AddFloatField(parent, prefix + " Approach", data.approach, value => data.approach = value);
        AddFloatField(parent, prefix + " Area", data.area, value => data.area = value);
        AddFloatField(parent, prefix + " Other", data.other, value => data.other = value);
    }

    private void AddTextField(VisualElement parent, string label, string initial,
        Action<string> onChanged, bool multiline = false)
    {
        VisualElement field = NewField(parent, label);
        if (multiline)
        {
            field.AddToClassList("cms-field-wide");
            field.style.flexBasis = new Length(100, LengthUnit.Percent);
        }
        TextField input = new TextField { value = initial ?? string.Empty, multiline = multiline };
        input.AddToClassList("cms-input");
        input.style.minHeight = multiline ? 84 : 38;
        input.style.flexGrow = 1;
        input.style.backgroundColor = new Color(0.96f, 0.97f, 0.98f);
        if (multiline)
            input.AddToClassList("cms-input-multiline");
        input.RegisterValueChangedCallback(evt => onChanged(evt.newValue));
        field.Add(input);
    }

    private void AddFloatField(VisualElement parent, string label, float initial,
        Action<float> onChanged)
    {
        VisualElement field = NewField(parent, label);
        FloatField input = new FloatField { value = initial };
        input.AddToClassList("cms-input");
        input.style.minHeight = 38;
        input.style.flexGrow = 1;
        input.style.backgroundColor = new Color(0.96f, 0.97f, 0.98f);
        input.RegisterValueChangedCallback(evt => onChanged(evt.newValue));
        field.Add(input);
    }

    private void AddIntegerField(VisualElement parent, string label, int initial,
        Action<int> onChanged)
    {
        VisualElement field = NewField(parent, label);
        IntegerField input = new IntegerField { value = initial };
        input.AddToClassList("cms-input");
        input.style.minHeight = 38;
        input.style.flexGrow = 1;
        input.style.backgroundColor = new Color(0.96f, 0.97f, 0.98f);
        input.RegisterValueChangedCallback(evt => onChanged(evt.newValue));
        field.Add(input);
    }

    private void AddDropdownField(VisualElement parent, string label, string current,
        string[] choices, Action<string> onChanged)
    {
        VisualElement field = NewField(parent, label);
        int index = Array.IndexOf(choices, current);
        DropdownField dropdown = new DropdownField(choices.ToList(), Mathf.Max(0, index));
        dropdown.AddToClassList("cms-input");
        dropdown.style.minHeight = 38;
        dropdown.style.flexGrow = 1;
        dropdown.style.backgroundColor = new Color(0.96f, 0.97f, 0.98f);
        dropdown.RegisterValueChangedCallback(evt => onChanged(evt.newValue));
        field.Add(dropdown);
    }

    private void AddMediaPicker(VisualElement parent, string label, bool image,
        Func<string> getPath, Action<string> setPath)
    {
        VisualElement field = NewField(parent, label);
        field.AddToClassList("cms-field-wide");
        field.style.flexBasis = new Length(100, LengthUnit.Percent);
        Label fileLabel = new Label(string.IsNullOrEmpty(getPath())
            ? "No file selected" : Path.GetFileName(getPath()));
        fileLabel.AddToClassList("cms-help");
        Button chooseButton = new Button(() =>
        {
            try
            {
                bool selected = image
                    ? RTRWindowsFilePicker.TryPickImage(out string path)
                    : RTRWindowsFilePicker.TryPickAudio(out path);
                if (!selected)
                {
                    fileLabel.text = "No new file selected";
                    return;
                }
                setPath(path);
                fileLabel.text = Path.GetFileName(path);
            }
            catch (Exception exception)
            {
                fileLabel.text = "File picker failed";
                Debug.LogError("Could not select " + label + ": " + exception.Message, this);
            }
        }) { text = label };
        chooseButton.AddToClassList("cms-button");
        field.Add(fileLabel);
        field.Add(chooseButton);
    }

    private VisualElement AddSection(string name)
    {
        VisualElement section = new VisualElement();
        section.AddToClassList("cms-section");
        section.style.flexDirection = FlexDirection.Row;
        section.style.paddingTop = 15;
        section.style.paddingBottom = 15;
        section.style.borderBottomWidth = 1;
        section.style.borderBottomColor = new Color(0.88f, 0.90f, 0.92f);
        Label sectionName = new Label(name);
        sectionName.AddToClassList("cms-section-name");
        sectionName.style.width = new Length(22, LengthUnit.Percent);
        sectionName.style.minWidth = 125;
        sectionName.style.unityFontStyleAndWeight = FontStyle.Bold;
        VisualElement fields = new VisualElement();
        fields.AddToClassList("cms-section-fields");
        fields.AddToClassList("cms-field-grid");
        fields.style.flexGrow = 1;
        fields.style.flexDirection = FlexDirection.Row;
        fields.style.flexWrap = Wrap.Wrap;
        section.Add(sectionName);
        section.Add(fields);
        content.Add(section);
        return fields;
    }

    private VisualElement NewField(VisualElement parent, string label)
    {
        VisualElement field = new VisualElement();
        field.AddToClassList("cms-field");
        field.style.flexGrow = 1;
        field.style.flexBasis = 260;
        field.style.minWidth = 210;
        field.style.marginRight = 14;
        field.style.marginBottom = 12;
        Label fieldLabel = new Label(label);
        fieldLabel.AddToClassList("cms-field-label");
        fieldLabel.style.fontSize = 13;
        fieldLabel.style.marginBottom = 5;
        field.Add(fieldLabel);
        parent.Add(field);
        return field;
    }

    private VisualElement NewCard(VisualElement parent, string heading)
    {
        VisualElement card = new VisualElement();
        card.AddToClassList("cms-card");
        card.style.width = new Length(100, LengthUnit.Percent);
        card.style.flexBasis = new Length(100, LengthUnit.Percent);
        card.style.flexGrow = 1;
        card.style.backgroundColor = new Color(0.98f, 0.985f, 0.99f);
        card.style.borderTopWidth = 1;
        card.style.borderBottomWidth = 1;
        card.style.borderLeftWidth = 1;
        card.style.borderRightWidth = 1;
        card.style.borderTopColor = new Color(0.88f, 0.90f, 0.92f);
        card.style.borderBottomColor = new Color(0.88f, 0.90f, 0.92f);
        card.style.borderLeftColor = new Color(0.88f, 0.90f, 0.92f);
        card.style.borderRightColor = new Color(0.88f, 0.90f, 0.92f);
        card.style.borderTopLeftRadius = 5;
        card.style.borderTopRightRadius = 5;
        card.style.borderBottomLeftRadius = 5;
        card.style.borderBottomRightRadius = 5;
        card.style.paddingLeft = 16;
        card.style.paddingRight = 16;
        card.style.paddingTop = 14;
        card.style.paddingBottom = 14;
        card.style.marginTop = 10;
        card.style.marginBottom = 8;
        Label titleLabel = new Label(heading);
        titleLabel.AddToClassList("cms-card-heading");
        titleLabel.style.fontSize = 16;
        titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        card.Add(titleLabel);
        parent.Add(card);
        return card;
    }

    private void AddHelp(VisualElement parent, string text)
    {
        Label help = new Label(string.IsNullOrWhiteSpace(text) ? "(empty)" : text);
        help.AddToClassList("cms-help");
        help.style.flexBasis = new Length(100, LengthUnit.Percent);
        help.style.color = new Color(0.41f, 0.45f, 0.49f);
        help.style.fontSize = 13;
        help.style.whiteSpace = WhiteSpace.Normal;
        parent.Add(help);
    }

    private VisualElement AddActionsRow(VisualElement parent)
    {
        VisualElement row = new VisualElement();
        row.AddToClassList("cms-card-actions");
        row.style.flexDirection = FlexDirection.Row;
        row.style.flexWrap = Wrap.Wrap;
        parent.Add(row);
        return row;
    }

    private void AddAction(VisualElement parent, string label, Action action,
        bool danger = false)
    {
        Button button = new Button(action) { text = label };
        button.AddToClassList("cms-button");
        StyleButtons(button);
        if (danger)
            button.AddToClassList("cms-button-danger");
        parent.Add(button);
    }

    private static void StyleButtons(params Button[] buttons)
    {
        foreach (Button button in buttons)
        {
            if (button == null)
                continue;
            button.style.flexGrow = 0;
            button.style.flexShrink = 0;
            button.style.minHeight = 38;
            button.style.paddingLeft = 15;
            button.style.paddingRight = 15;
            button.style.marginRight = 8;
            button.style.backgroundColor = new Color(0.93f, 0.95f, 0.96f);
            button.style.color = new Color(0.18f, 0.23f, 0.27f);
            button.style.borderTopLeftRadius = 4;
            button.style.borderTopRightRadius = 4;
            button.style.borderBottomLeftRadius = 4;
            button.style.borderBottomRightRadius = 4;
        }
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
        screen = CmsScreen.Phases;
        RenderScreen();
    }

    private void RemovePhase(PaperPhaseJson phase)
    {
        draft.phases.Remove(phase);
        if (selectedPhase == phase)
        {
            selectedPhase = draft.phases.FirstOrDefault();
            selectedQuestion = null;
            selectedInteraction = null;
        }
        RenderScreen();
    }

    private void OpenPhase(PaperPhaseJson phase)
    {
        selectedPhase = phase;
        selectedQuestion = phase.questions.FirstOrDefault();
        selectedInteraction = null;
        screen = CmsScreen.Questions;
        RenderScreen();
    }

    private void AddQuestion()
    {
        PaperQuestionJson question = new PaperQuestionJson
        {
            scenarioType = ScenarioChoices[0],
            interactions = new List<PaperInteractionJson>()
        };
        selectedPhase.questions.Add(question);
        selectedQuestion = question;
        screen = CmsScreen.Question;
        RenderScreen();
    }

    private void RemoveQuestion(PaperQuestionJson question)
    {
        selectedPhase.questions.Remove(question);
        if (selectedQuestion == question)
            selectedQuestion = selectedPhase.questions.FirstOrDefault();
        selectedInteraction = null;
        RenderScreen();
    }

    private void OpenQuestion(PaperQuestionJson question)
    {
        selectedQuestion = question;
        screen = CmsScreen.Question;
        RenderScreen();
    }

    private void OpenInteractions(PaperQuestionJson question)
    {
        selectedQuestion = question;
        screen = CmsScreen.Interactions;
        RenderScreen();
    }

    private void AddInteraction()
    {
        selectedQuestion.requiresATCInteraction = true;
        selectedQuestion.answer = string.Empty;
        selectedInteraction = new PaperInteractionJson();
        selectedQuestion.interactions.Add(selectedInteraction);
        screen = CmsScreen.Interaction;
        RenderScreen();
    }

    private void RemoveInteraction(PaperInteractionJson interaction)
    {
        selectedQuestion.interactions.Remove(interaction);
        if (selectedInteraction == interaction)
            selectedInteraction = null;
        RenderScreen();
    }

    private void OpenInteraction(PaperInteractionJson interaction)
    {
        selectedInteraction = interaction;
        screen = CmsScreen.Interaction;
        RenderScreen();
    }

    private void GoBack()
    {
        switch (screen)
        {
            case CmsScreen.Aircraft: screen = CmsScreen.Paper; break;
            case CmsScreen.Frequencies: screen = CmsScreen.Aircraft; break;
            case CmsScreen.Metar: screen = CmsScreen.Frequencies; break;
            case CmsScreen.Phases: screen = CmsScreen.Metar; break;
            case CmsScreen.Questions: screen = CmsScreen.Phases; break;
            case CmsScreen.Question: screen = CmsScreen.Questions; break;
            case CmsScreen.Interactions: screen = CmsScreen.Question; break;
            case CmsScreen.Interaction: screen = CmsScreen.Interactions; break;
            default: return;
        }
        RenderScreen();
    }

    private void GoNext()
    {
        switch (screen)
        {
            case CmsScreen.Paper: screen = CmsScreen.Aircraft; break;
            case CmsScreen.Aircraft: screen = CmsScreen.Frequencies; break;
            case CmsScreen.Frequencies: screen = CmsScreen.Metar; break;
            case CmsScreen.Metar:
                if (draft.phases.Count == 0)
                    AddPhase();
                selectedPhase = selectedPhase ?? draft.phases[0];
                screen = CmsScreen.Phases;
                break;
            case CmsScreen.Phases:
                if (selectedPhase == null) return;
                selectedQuestion = selectedPhase.questions.FirstOrDefault();
                screen = CmsScreen.Questions;
                break;
            case CmsScreen.Questions:
                if (selectedQuestion == null) return;
                screen = CmsScreen.Question;
                break;
            case CmsScreen.Question:
                screen = selectedQuestion.requiresATCInteraction
                    ? CmsScreen.Interactions : CmsScreen.Questions;
                break;
            case CmsScreen.Interactions: screen = CmsScreen.Phases; break;
            case CmsScreen.Interaction: screen = CmsScreen.Interactions; break;
        }
        RenderScreen();
    }

    private void UpdateProgress()
    {
        int questions = 0;
        int interactions = 0;
        foreach (PaperPhaseJson phase in draft.phases)
        {
            questions += phase.questions.Count;
            foreach (PaperQuestionJson question in phase.questions)
                interactions += question.interactions.Count;
        }
        string location = screen.ToString();
        if (selectedPhase != null &&
            (screen == CmsScreen.Questions || screen == CmsScreen.Question ||
             screen == CmsScreen.Interactions || screen == CmsScreen.Interaction))
            location += "  •  " + selectedPhase.flightPhase;
        progress.text = location + "    |    Phases " + draft.phases.Count +
            "  •  Questions " + questions + "  •  Interactions " + interactions;
    }

    private void UpdateNavigation()
    {
        backButton.SetEnabled(screen != CmsScreen.Paper);
        bool canContinue = true;
        string label;
        switch (screen)
        {
            case CmsScreen.Paper: label = "Aircraft →"; break;
            case CmsScreen.Aircraft: label = "Frequencies →"; break;
            case CmsScreen.Frequencies: label = "METAR →"; break;
            case CmsScreen.Metar: label = "Phases →"; break;
            case CmsScreen.Phases: label = "Questions →"; canContinue = selectedPhase != null; break;
            case CmsScreen.Questions: label = "Edit question →"; canContinue = selectedQuestion != null; break;
            case CmsScreen.Question:
                label = selectedQuestion.requiresATCInteraction ? "Interactions →" : "Questions →";
                break;
            case CmsScreen.Interactions: label = "Phases →"; break;
            default: label = "Interactions →"; break;
        }
        nextButton.text = label;
        nextButton.SetEnabled(canContinue);
    }

    private void SavePaper()
    {
        string path = string.IsNullOrEmpty(editingPaperPath)
            ? RTRPaperFileStore.SaveNewPaper(draft, out string error)
            : RTRPaperFileStore.UpdatePaper(draft, editingPaperPath, out error);
        if (string.IsNullOrEmpty(path))
        {
            status.text = error;
            return;
        }
        string savedTitle = draft.title;
        CloseCms();
        selectionMenu.RefreshPaperCatalog();
        Debug.Log("Saved local RTR paper '" + savedTitle + "' to " + path, this);
    }

    private void OnDestroy()
    {
        if (runtimePanelSettings != null)
            Destroy(runtimePanelSettings);
    }
}

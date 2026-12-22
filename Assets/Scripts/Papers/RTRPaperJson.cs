using System;
using System.Collections.Generic;

[Serializable]
public sealed class RTRPaperJson
{
    public int schemaVersion = 1;
    public string id;
    public string title;
    public PaperAircraftJson aircraftInformation = new PaperAircraftJson();
    public PaperFrequencyJson baseFrequency = new PaperFrequencyJson();
    public PaperFrequencyJson destinationFrequency = new PaperFrequencyJson();
    public PaperMetarJson metarInformation = new PaperMetarJson();
    public List<PaperPhaseJson> phases = new List<PaperPhaseJson>();
}

[Serializable]
public sealed class PaperAircraftJson
{
    public string callSign;
    public string type;
    public string operatorName;
    public string registration;
    public string departure;
    public string destination;
    public string route;
    public string level;
    public string flightRules;
    public int squawk;
    public string otherInfo;
}

[Serializable]
public sealed class PaperFrequencyJson
{
    public float smc;
    public float tower;
    public float approach;
    public float area;
    public float other;
}

[Serializable]
public sealed class PaperMetarJson
{
    public string station;
    public string time;
    public string wind;
    public string visibility;
    public float temperature;
    public float dewpoint;
    public float qnh;
    public string weather;
    public string trend;
    public string otherInfo;
}

[Serializable]
public sealed class PaperPhaseJson
{
    public string flightPhase;
    public string mapFile;
    public List<PaperQuestionJson> questions = new List<PaperQuestionJson>();

    [NonSerialized] public string mapSourcePath;
}

[Serializable]
public sealed class PaperQuestionJson
{
    public string question;
    public string description;
    public string scenarioType;
    public string answer;
    public bool requiresATCInteraction;
    public List<PaperInteractionJson> interactions = new List<PaperInteractionJson>();
}

[Serializable]
public sealed class PaperInteractionJson
{
    public string atcQuestion;
    public string atcAudioFile;
    public string expectedAnswer;
    public string atcWrongAnswerResponse;
    public string atcWrongAnswerAudioFile;

    [NonSerialized] public string atcAudioSourcePath;
    [NonSerialized] public string atcWrongAnswerAudioSourcePath;
}

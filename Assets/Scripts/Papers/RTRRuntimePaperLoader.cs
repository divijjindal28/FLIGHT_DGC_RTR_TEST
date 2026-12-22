using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public static class RTRRuntimePaperLoader
{
    public static IEnumerator LoadPaper(
        string paperFilePath,
        Action<RTRDataSet, List<UnityEngine.Object>, string> completed)
    {
        if (!RTRPaperFileStore.TryRead(
                paperFilePath,
                out RTRPaperJson paper,
                out string readError))
        {
            completed?.Invoke(null, null, readError);
            yield break;
        }

        List<UnityEngine.Object> ownedAssets = new List<UnityEngine.Object>();
        string error = null;

        RTRDataSet dataSet = Create<RTRDataSet>(ownedAssets);
        dataSet.name = paper.title;
        dataSet.testHeading = paper.title;

        AircraftInformationData aircraft = Create<AircraftInformationData>(ownedAssets);
        CopyAircraft(paper.aircraftInformation, aircraft);
        dataSet.aircraftInformation = aircraft;

        AircraftFrequencyData baseFrequency = Create<AircraftFrequencyData>(ownedAssets);
        baseFrequency.frequencyType = FrequencyType.Base;
        CopyFrequency(paper.baseFrequency, baseFrequency);
        dataSet.baseFrequency = baseFrequency;

        AircraftFrequencyData destinationFrequency =
            Create<AircraftFrequencyData>(ownedAssets);
        destinationFrequency.frequencyType = FrequencyType.Destination;
        CopyFrequency(paper.destinationFrequency, destinationFrequency);
        dataSet.destinationFrequency = destinationFrequency;

        METARInfoData metar = Create<METARInfoData>(ownedAssets);
        CopyMetar(paper.metarInformation, metar);
        dataSet.metarInformation = metar;

        dataSet.phase = new List<PhaseElement>();
        for (int phaseIndex = 0; phaseIndex < paper.phases.Count; phaseIndex++)
        {
            PaperPhaseJson sourcePhase = paper.phases[phaseIndex];
            Enum.TryParse(sourcePhase.flightPhase, true, out FlightPhase flightPhase);

            Sprite map = null;
            if (!string.IsNullOrWhiteSpace(sourcePhase.mapFile))
            {
                string mapPath = RTRPaperFileStore.ResolveMediaPath(
                    paperFilePath,
                    sourcePhase.mapFile);
                map = LoadSprite(mapPath, ownedAssets, out error);
                if (!string.IsNullOrEmpty(error))
                    break;
            }

            FlightPhaseData phaseData = Create<FlightPhaseData>(ownedAssets);
            phaseData.name = flightPhase + " - " + (phaseIndex + 1);
            phaseData.flightPhase = flightPhase;
            phaseData.questions = new List<QuestionData>();

            for (int questionIndex = 0;
                 questionIndex < sourcePhase.questions.Count;
                 questionIndex++)
            {
                PaperQuestionJson sourceQuestion = sourcePhase.questions[questionIndex];
                QuestionData question = Create<QuestionData>(ownedAssets);
                question.name = "Question " + (questionIndex + 1);
                question.question = sourceQuestion.question;
                question.description = sourceQuestion.description;
                question.answer = sourceQuestion.answer;
                question.studentAnswer = string.Empty;
                question.explanation = string.Empty;
                question.isCorrectAnswer = false;
                question.requiresATCInteraction = sourceQuestion.requiresATCInteraction;
                Enum.TryParse(sourceQuestion.scenarioType, true, out ScenarioType scenarioType);
                question.scenarioType = scenarioType;
                question.interactions = new List<RTRInteractionData>();

                for (int interactionIndex = 0;
                     interactionIndex < sourceQuestion.interactions.Count;
                     interactionIndex++)
                {
                    PaperInteractionJson sourceInteraction =
                        sourceQuestion.interactions[interactionIndex];
                    RTRInteractionData interaction =
                        Create<RTRInteractionData>(ownedAssets);
                    interaction.name = "Interaction " + (interactionIndex + 1);
                    interaction.atcQuestion = sourceInteraction.atcQuestion;
                    interaction.expectedAnswer = sourceInteraction.expectedAnswer;
                    interaction.atcWrongAnswerResponse =
                        sourceInteraction.atcWrongAnswerResponse;
                    interaction.studentAnswer = string.Empty;
                    interaction.explanation = string.Empty;
                    interaction.isCorrectAnswer = false;
                    interaction.hasBeenAttempted = false;

                    if (!string.IsNullOrWhiteSpace(sourceInteraction.atcAudioFile))
                    {
                        string audioPath = RTRPaperFileStore.ResolveMediaPath(
                            paperFilePath,
                            sourceInteraction.atcAudioFile);
                        yield return LoadAudio(
                            audioPath,
                            clip => interaction.atcAudio = clip,
                            message => error = message);
                    }

                    if (string.IsNullOrWhiteSpace(error) &&
                        !string.IsNullOrWhiteSpace(
                            sourceInteraction.atcWrongAnswerAudioFile))
                    {
                        string audioPath = RTRPaperFileStore.ResolveMediaPath(
                            paperFilePath,
                            sourceInteraction.atcWrongAnswerAudioFile);
                        yield return LoadAudio(
                            audioPath,
                            clip => interaction.atcWrongAnswerAudio = clip,
                            message => error = message);
                    }

                    if (!string.IsNullOrWhiteSpace(error))
                        break;

                    question.interactions.Add(interaction);
                }

                if (!string.IsNullOrWhiteSpace(error))
                    break;

                phaseData.questions.Add(question);
            }

            if (!string.IsNullOrWhiteSpace(error))
                break;

            dataSet.phase.Add(new PhaseElement
            {
                flightPhase = flightPhase,
                map = map,
                flightPhaseData = phaseData
            });
        }

        if (!string.IsNullOrWhiteSpace(error))
        {
            DestroyAssets(ownedAssets);
            completed?.Invoke(null, null, error);
            yield break;
        }

        completed?.Invoke(dataSet, ownedAssets, null);
    }

    public static void DestroyAssets(List<UnityEngine.Object> assets)
    {
        if (assets == null)
            return;

        foreach (UnityEngine.Object asset in assets)
        {
            if (asset != null)
                UnityEngine.Object.Destroy(asset);
        }
    }

    private static T Create<T>(List<UnityEngine.Object> ownedAssets)
        where T : ScriptableObject
    {
        T asset = ScriptableObject.CreateInstance<T>();
        ownedAssets.Add(asset);
        return asset;
    }

    private static Sprite LoadSprite(
        string path,
        List<UnityEngine.Object> ownedAssets,
        out string error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            error = "A selected map image is missing from this paper's media folder.";
            return null;
        }

        try
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.Destroy(texture);
                error = "Could not read map image: " + Path.GetFileName(path);
                return null;
            }

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f));
            ownedAssets.Add(sprite);
            ownedAssets.Add(texture);
            return sprite;
        }
        catch (Exception exception)
        {
            error = "Could not load map image: " + exception.Message;
            return null;
        }
    }

    private static IEnumerator LoadAudio(
        string path,
        Action<AudioClip> setClip,
        Action<string> setError)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            setError("A selected audio file is missing from this paper's media folder.");
            yield break;
        }

        AudioType audioType = GetAudioType(path);
        using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(
                   new Uri(path).AbsoluteUri,
                   audioType))
        {
            request.timeout = 60;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                setError("Could not load audio '" + Path.GetFileName(path) +
                    "': " + request.error);
                yield break;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
            if (clip == null)
            {
                setError("The audio file could not be decoded: " + Path.GetFileName(path));
                yield break;
            }

            setClip(clip);
        }
    }

    private static AudioType GetAudioType(string path)
    {
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".mp3": return AudioType.MPEG;
            case ".ogg": return AudioType.OGGVORBIS;
            case ".aif":
            case ".aiff": return AudioType.AIFF;
            default: return AudioType.WAV;
        }
    }

    private static void CopyAircraft(PaperAircraftJson source, AircraftInformationData target)
    {
        target.callSign = source.callSign;
        target.type = source.type;
        target.operatorName = source.operatorName;
        target.registration = source.registration;
        target.departure = source.departure;
        target.destination = source.destination;
        target.route = source.route;
        target.level = source.level;
        target.flightRules = source.flightRules;
        target.squawk = source.squawk;
        target.otherInfo = source.otherInfo;
    }

    private static void CopyFrequency(PaperFrequencyJson source, AircraftFrequencyData target)
    {
        target.smc = source.smc;
        target.tower = source.tower;
        target.approach = source.approach;
        target.area = source.area;
        target.other = source.other;
    }

    private static void CopyMetar(PaperMetarJson source, METARInfoData target)
    {
        target.station = source.station;
        target.time = source.time;
        target.wind = source.wind;
        target.visibility = source.visibility;
        target.temperature = source.temperature;
        target.dewpoint = source.dewpoint;
        target.qnh = source.qnh;
        target.weather = source.weather;
        target.trend = source.trend;
        target.otherInfo = source.otherInfo;
    }
}

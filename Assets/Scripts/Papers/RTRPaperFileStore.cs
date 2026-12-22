using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public static class RTRPaperFileStore
{
    public const string PaperFileName = "paper.json";
    public const string PaperFolderName = "RTRPapers";

    public static string PapersRoot =>
        Path.Combine(Application.persistentDataPath, PaperFolderName);

    public static string SaveNewPaper(RTRPaperJson paper, out string error)
    {
        error = Validate(paper);
        if (!string.IsNullOrEmpty(error))
            return null;

        string paperId = Guid.NewGuid().ToString("N");
        string paperDirectory = Path.Combine(PapersRoot, paperId);
        string mediaDirectory = Path.Combine(paperDirectory, "media");

        try
        {
            Directory.CreateDirectory(mediaDirectory);
            paper.id = paperId;

            for (int phaseIndex = 0; phaseIndex < paper.phases.Count; phaseIndex++)
            {
                PaperPhaseJson phase = paper.phases[phaseIndex];
                phase.mapFile = CopyMedia(
                    phase.mapSourcePath,
                    mediaDirectory,
                    "phase_" + phaseIndex + "_map");

                for (int questionIndex = 0;
                     questionIndex < phase.questions.Count;
                     questionIndex++)
                {
                    PaperQuestionJson question = phase.questions[questionIndex];
                    for (int interactionIndex = 0;
                         interactionIndex < question.interactions.Count;
                         interactionIndex++)
                    {
                        PaperInteractionJson interaction =
                            question.interactions[interactionIndex];
                        string prefix = "phase_" + phaseIndex + "_question_" +
                            questionIndex + "_interaction_" + interactionIndex;

                        interaction.atcAudioFile = CopyMedia(
                            interaction.atcAudioSourcePath,
                            mediaDirectory,
                            prefix + "_atc");
                        interaction.atcWrongAnswerAudioFile = CopyMedia(
                            interaction.atcWrongAnswerAudioSourcePath,
                            mediaDirectory,
                            prefix + "_wrong");
                    }
                }
            }

            string json = JsonUtility.ToJson(paper, true);
            string temporaryPath = Path.Combine(paperDirectory, "paper.json.tmp");
            string finalPath = Path.Combine(paperDirectory, PaperFileName);
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(false));
            File.Move(temporaryPath, finalPath);
            return finalPath;
        }
        catch (Exception exception)
        {
            if (Directory.Exists(paperDirectory))
            {
                try
                {
                    Directory.Delete(paperDirectory, true);
                }
                catch
                {
                    // Preserve the original save error for the CMS UI.
                }
            }

            error = "Could not save the paper: " + exception.Message;
            return null;
        }
    }

    public static string UpdatePaper(
        RTRPaperJson paper,
        string paperFilePath,
        out string error)
    {
        error = Validate(paper);
        if (!string.IsNullOrEmpty(error))
            return null;

        try
        {
            string fullPath = Path.GetFullPath(paperFilePath);
            string root = Path.GetFullPath(PapersRoot)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetFileName(fullPath), PaperFileName,
                    StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(fullPath))
            {
                error = "The selected paper file is no longer available in the local paper folder.";
                return null;
            }

            string paperDirectory = Path.GetDirectoryName(fullPath);
            string mediaDirectory = Path.Combine(paperDirectory, "media");
            Directory.CreateDirectory(mediaDirectory);
            paper.id = Path.GetFileName(paperDirectory);

            for (int phaseIndex = 0; phaseIndex < paper.phases.Count; phaseIndex++)
            {
                PaperPhaseJson phase = paper.phases[phaseIndex];
                phase.mapFile = UpdateMedia(
                    phase.mapSourcePath, phase.mapFile, mediaDirectory,
                    "phase_" + phaseIndex + "_map");

                for (int questionIndex = 0; questionIndex < phase.questions.Count; questionIndex++)
                {
                    PaperQuestionJson question = phase.questions[questionIndex];
                    for (int interactionIndex = 0;
                         interactionIndex < question.interactions.Count;
                         interactionIndex++)
                    {
                        PaperInteractionJson interaction = question.interactions[interactionIndex];
                        string prefix = "phase_" + phaseIndex + "_question_" +
                            questionIndex + "_interaction_" + interactionIndex;
                        interaction.atcAudioFile = UpdateMedia(
                            interaction.atcAudioSourcePath, interaction.atcAudioFile,
                            mediaDirectory, prefix + "_atc");
                        interaction.atcWrongAnswerAudioFile = UpdateMedia(
                            interaction.atcWrongAnswerAudioSourcePath,
                            interaction.atcWrongAnswerAudioFile,
                            mediaDirectory, prefix + "_wrong");
                    }
                }
            }

            string temporaryPath = fullPath + ".tmp";
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(paper, true),
                new UTF8Encoding(false));
            File.Copy(temporaryPath, fullPath, true);
            File.Delete(temporaryPath);
            return fullPath;
        }
        catch (Exception exception)
        {
            error = "Could not update the paper: " + exception.Message;
            return null;
        }
    }

    public static List<string> FindPaperFiles(out List<string> errors)
    {
        errors = new List<string>();
        List<string> files = new List<string>();
        if (!Directory.Exists(PapersRoot))
            return files;

        try
        {
            string[] candidates = Directory.GetFiles(
                PapersRoot,
                PaperFileName,
                SearchOption.AllDirectories);

            foreach (string candidate in candidates)
            {
                if (TryRead(candidate, out _, out string error))
                    files.Add(candidate);
                else
                    errors.Add(Path.GetFileName(Path.GetDirectoryName(candidate)) +
                        ": " + error);
            }
        }
        catch (Exception exception)
        {
            errors.Add("Could not scan local papers: " + exception.Message);
        }

        files.Sort(StringComparer.OrdinalIgnoreCase);
        return files;
    }

    public static bool TryRead(
        string path,
        out RTRPaperJson paper,
        out string error)
    {
        paper = null;
        error = null;

        try
        {
            paper = JsonUtility.FromJson<RTRPaperJson>(File.ReadAllText(path));
            error = Validate(paper);
            if (!string.IsNullOrEmpty(error))
            {
                paper = null;
                return false;
            }

            return true;
        }
        catch (Exception exception)
        {
            error = "Invalid paper JSON: " + exception.Message;
            return false;
        }
    }

    public static string ResolveMediaPath(string paperFilePath, string mediaFile)
    {
        if (string.IsNullOrWhiteSpace(mediaFile))
            return null;

        string normalized = mediaFile.Replace('/', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(normalized) ||
            normalized.Split(Path.DirectorySeparatorChar).Length != 2 ||
            !string.Equals(
                normalized.Split(Path.DirectorySeparatorChar)[0],
                "media",
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return Path.GetFullPath(Path.Combine(
            Path.GetDirectoryName(paperFilePath),
            normalized));
    }

    private static string Validate(RTRPaperJson paper)
    {
        if (paper == null)
            return "Paper data is empty.";
        if (paper.schemaVersion != 1)
            return "This paper format version is not supported.";
        if (string.IsNullOrWhiteSpace(paper.title))
            return "Enter a paper title.";
        if (paper.aircraftInformation == null)
            return "Aircraft information is missing.";
        if (paper.baseFrequency == null || paper.destinationFrequency == null)
            return "Base and destination frequency details are required.";
        if (paper.metarInformation == null)
            return "METAR information is missing.";
        if (paper.phases == null || paper.phases.Count == 0)
            return "Add at least one phase.";

        for (int phaseIndex = 0; phaseIndex < paper.phases.Count; phaseIndex++)
        {
            PaperPhaseJson phase = paper.phases[phaseIndex];
            if (phase == null ||
                !Enum.TryParse(phase.flightPhase, true, out FlightPhase _))
            {
                return "Phase " + (phaseIndex + 1) +
                    " needs a valid phase name (General, PreDeparture, EnRoute, or Arrival).";
            }

            if (phase.questions == null || phase.questions.Count == 0)
                return "Add at least one question to phase " + (phaseIndex + 1) + ".";

            for (int questionIndex = 0;
                 questionIndex < phase.questions.Count;
                 questionIndex++)
            {
                PaperQuestionJson question = phase.questions[questionIndex];
                if (question == null || string.IsNullOrWhiteSpace(question.question))
                    return "Enter question text for phase " + (phaseIndex + 1) +
                        ", question " + (questionIndex + 1) + ".";
                if (!question.requiresATCInteraction &&
                    string.IsNullOrWhiteSpace(question.answer))
                    return "Enter an expected answer for phase " + (phaseIndex + 1) +
                        ", question " + (questionIndex + 1) + ".";
                if (!Enum.TryParse(question.scenarioType, true, out ScenarioType _))
                    return "Choose a valid scenario type for phase " + (phaseIndex + 1) +
                        ", question " + (questionIndex + 1) + ".";

                if (question.interactions == null)
                    question.interactions = new List<PaperInteractionJson>();
                if (question.requiresATCInteraction && question.interactions.Count == 0)
                    return "Add at least one ATC interaction to question " +
                        (questionIndex + 1) + " in phase " + (phaseIndex + 1) + ".";

                for (int interactionIndex = 0;
                     interactionIndex < question.interactions.Count;
                     interactionIndex++)
                {
                    PaperInteractionJson interaction =
                        question.interactions[interactionIndex];
                    if (interaction == null ||
                        (interactionIndex > 0 &&
                         string.IsNullOrWhiteSpace(interaction.atcQuestion)) ||
                        string.IsNullOrWhiteSpace(interaction.expectedAnswer))
                    {
                        return interactionIndex == 0
                            ? "The first interaction needs an expected pilot answer."
                            : "Each interaction after the first needs an ATC prompt and expected pilot answer.";
                    }
                }
            }
        }

        return null;
    }

    private static string CopyMedia(string sourcePath, string mediaDirectory, string name)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            return string.Empty;
        if (!File.Exists(sourcePath))
            return string.Empty;

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        string destinationName = name + extension;
        File.Copy(sourcePath, Path.Combine(mediaDirectory, destinationName), true);
        return "media/" + destinationName;
    }

    private static string UpdateMedia(
        string sourcePath,
        string currentMediaFile,
        string mediaDirectory,
        string name)
    {
        // No new selection means preserve the current media reference.
        if (string.IsNullOrWhiteSpace(sourcePath))
            return currentMediaFile ?? string.Empty;
        if (!File.Exists(sourcePath))
            return currentMediaFile ?? string.Empty;

        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        string destinationName = name + extension;
        string destinationPath = Path.GetFullPath(Path.Combine(mediaDirectory, destinationName));
        if (string.Equals(Path.GetFullPath(sourcePath), destinationPath,
                StringComparison.OrdinalIgnoreCase))
            return "media/" + destinationName;

        File.Copy(sourcePath, destinationPath, true);
        return "media/" + destinationName;
    }
}


using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InteractionResultItemUI : MonoBehaviour
{
    [Header("Text Fields")]
    [SerializeField] private TMP_Text atcQuestionText;
    [SerializeField] private TMP_Text studentAnswerText;
    [SerializeField] private TMP_Text expectedAnswerText;
    [SerializeField] private TMP_Text explanationText;
    [SerializeField] private TMP_Text correctnessText;

    [Header("Background")]
    [SerializeField] private Image backgroundImage;

    [Header("Colors")]
    [SerializeField] private Color correctColor = Color.green;
    [SerializeField] private Color incorrectColor = Color.red;
    [SerializeField] private Color notAttemptedColor = Color.gray;

    public void Populate(RTRInteractionData interaction)
    {
        if (interaction == null)
        {
            Debug.LogError(
                "InteractionResultItemUI: Interaction data is null.", this);
            return;
        }

        if (atcQuestionText != null)
            atcQuestionText.text = interaction.atcQuestion ?? "";

        bool attempted = interaction.hasBeenAttempted;

        if (studentAnswerText != null)
        {
            studentAnswerText.text = attempted
                ? (interaction.studentAnswer ?? "")
                : "Not attempted";
        }

        if (expectedAnswerText != null)
            expectedAnswerText.text = interaction.expectedAnswer ?? "";

        if (explanationText != null)
        {
            explanationText.text = attempted
                ? (interaction.explanation ?? "")
                : "Not attempted";
        }

        if (correctnessText != null)
        {
            correctnessText.text = !attempted
                ? "Not attempted"
                : interaction.isCorrectAnswer ? "Correct" : "Incorrect";
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = !attempted
                ? notAttemptedColor
                : interaction.isCorrectAnswer ? correctColor : incorrectColor;
        }
    }
}

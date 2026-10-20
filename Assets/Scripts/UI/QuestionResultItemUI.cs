
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestionResultItemUI : MonoBehaviour
{
    [Header("Text Fields")]
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text studentAnswerText;
    [SerializeField] private TMP_Text expectedAnswerText;
    [SerializeField] private TMP_Text explanationText;
    [SerializeField] private TMP_Text correctnessText;

    [Header("Background")]
    [SerializeField] private Image backgroundImage;

    [Header("Colors")]
    [SerializeField] private Color correctColor = Color.green;
    [SerializeField] private Color incorrectColor = Color.red;

    public void Populate(QuestionData questionData)
    {
        if (questionData == null)
        {
            Debug.LogError(
                "QuestionResultItemUI: QuestionData is null.", this);
            return;
        }

        if (questionText != null)
            questionText.text = questionData.question ?? "";

        if (studentAnswerText != null)
            studentAnswerText.text = questionData.studentAnswer ?? "";

        if (expectedAnswerText != null)
            expectedAnswerText.text = questionData.answer ?? "";

        if (explanationText != null)
            explanationText.text = questionData.explanation ?? "";

        if (correctnessText != null)
        {
            correctnessText.text =
                questionData.isCorrectAnswer ? "Correct" : "Incorrect";
        }

        if (backgroundImage != null)
        {
            backgroundImage.color =
                questionData.isCorrectAnswer
                    ? correctColor
                    : incorrectColor;
        }
    }
}


using UnityEngine;
using TMPro;

public class InteractionQuestionResultItemUI : MonoBehaviour
{
    [Header("Parent Question")]
    [SerializeField] private TMP_Text questionText;

    [Header("Interaction Results")]
    [SerializeField] private InteractionResultItemUI interactionResultPrefab;
    [SerializeField] private Transform interactionResultsArea;

    public void Populate(QuestionData questionData)
    {
        if (questionData == null)
        {
            Debug.LogError(
                "InteractionQuestionResultItemUI: QuestionData is null.",
                this);
            return;
        }

        if (questionText != null)
            questionText.text = questionData.question ?? "";

        if (interactionResultPrefab == null ||
            interactionResultsArea == null)
        {
            Debug.LogError(
                "InteractionQuestionResultItemUI: Assign the interaction " +
                "result prefab and interaction results area.", this);
            return;
        }

        // Clear old child results if this card is populated again.
        for (int i = interactionResultsArea.childCount - 1; i >= 0; i--)
        {
            Destroy(interactionResultsArea.GetChild(i).gameObject);
        }

        if (questionData.interactions == null)
            return;

        foreach (RTRInteractionData interaction in questionData.interactions)
        {
            if (interaction == null)
                continue;

            InteractionResultItemUI resultItem =
                Instantiate(interactionResultPrefab, interactionResultsArea);

            resultItem.Populate(interaction);
        }
    }
}

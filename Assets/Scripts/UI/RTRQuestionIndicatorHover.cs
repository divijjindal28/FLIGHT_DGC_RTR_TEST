using UnityEngine;
using UnityEngine.EventSystems;

public sealed class RTRQuestionIndicatorHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    private RTRQuestionStatusTracker statusTracker;
    private QuestionData questionData;
    private bool isTooltipSurface;

    public void Initialize(
        RTRQuestionStatusTracker tracker,
        QuestionData question,
        bool tooltipSurface)
    {
        statusTracker = tracker;
        questionData = question;
        isTooltipSurface = tooltipSurface;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (statusTracker == null)
            return;

        if (isTooltipSurface)
        {
            statusTracker.KeepAnswerTooltipVisible();
            return;
        }

        statusTracker.ShowAnswerTooltip(
            questionData,
            transform as RectTransform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (statusTracker != null)
            statusTracker.ScheduleAnswerTooltipHide();
    }
}

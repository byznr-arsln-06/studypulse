using StudyPulse.Application.Modules.AiAssistant.DTOs;

namespace StudyPulse.Application.Modules.AiAssistant.Interfaces;

public interface IAiService
{
    Task<AiSummaryResponse> SummarizeAndGenerateCardsAsync(
        Guid userId,
        SummarizeNoteRequest request,
        CancellationToken cancellationToken = default);

    Task<AiStudyPlanSuggestionResponse> SuggestWeeklyPlanAsync(
        Guid userId,
        StudyPlanSuggestionRequest request,
        CancellationToken cancellationToken = default);
}

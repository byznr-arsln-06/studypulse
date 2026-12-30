using System.ComponentModel.DataAnnotations;

namespace StudyPulse.Application.Modules.AiAssistant.DTOs;

public sealed record SummarizeNoteRequest(
    [StringLength(200)] string Title,
    [Required(ErrorMessage = "Özetlenecek not içeriği boş olamaz."), StringLength(15000)] string Content);

public sealed record GeneratedFlashcardSuggestionDto(
    string FrontText,
    string BackText);

public sealed record AiSummaryResponse(
    string SummaryMarkdown,
    IReadOnlyList<string> KeyTakeaways,
    IReadOnlyList<GeneratedFlashcardSuggestionDto> SuggestedFlashcards);

public sealed record StudyPlanSuggestionRequest(
    [Range(30, 720)] int DailyMinutes,
    [Required] IReadOnlyList<string> WeakTopicNames);

public sealed record SuggestedStudyBlockDto(
    string TopicName,
    int RecommendedMinutes,
    string FocusTip);

public sealed record AiStudyPlanSuggestionResponse(
    string StrategyNote,
    IReadOnlyList<SuggestedStudyBlockDto> Blocks);

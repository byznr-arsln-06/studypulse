using System.ComponentModel.DataAnnotations;

namespace StudyPulse.Application.Modules.Flashcards.DTOs;

public sealed record FlashcardDeckDto(
    Guid Id,
    Guid? SubjectId,
    string? SubjectName,
    Guid? TopicId,
    string? TopicName,
    string Title,
    string? Description,
    int TotalCards,
    int DueTodayCount);

public sealed record CreateDeckRequest(
    Guid? SubjectId,
    Guid? TopicId,
    [Required(ErrorMessage = "Deste başlığı zorunludur."), StringLength(150, MinimumLength = 2)] string Title,
    [StringLength(500)] string? Description);

public sealed record FlashcardDto(
    Guid Id,
    Guid DeckId,
    string FrontText,
    string BackText,
    int RepetitionCount,
    double EaseFactor,
    int IntervalDays,
    DateTime NextReviewAtUtc);

public sealed record CreateFlashcardRequest(
    [Required(ErrorMessage = "Ön yüz metni zorunludur."), StringLength(1000)] string FrontText,
    [Required(ErrorMessage = "Arka yüz metni zorunludur."), StringLength(2000)] string BackText);

public sealed record ReviewFlashcardRequest([Range(0, 5)] int Quality); // 0 to 5 SM-2 rating

public sealed record Sm2ReviewResult(
    int RepetitionCount,
    double EaseFactor,
    int IntervalDays,
    DateTime NextReviewAtUtc);

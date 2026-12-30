using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Practice.DTOs;

public sealed record DailyPracticeLogDto(
    Guid Id,
    Guid SubjectId,
    string SubjectName,
    Guid? TopicId,
    string? TopicName,
    DateOnly PracticeDate,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    decimal NetScore,
    string? SourceName);

public sealed record LogDailyPracticeRequest(
    [Required] Guid SubjectId,
    Guid? TopicId,
    DateOnly PracticeDate,
    [Range(0, 1000)] int CorrectCount,
    [Range(0, 1000)] int WrongCount,
    [Range(0, 1000)] int BlankCount,
    [StringLength(150)] string? SourceName);

public sealed record MockExamSubjectInput(
    [Required] Guid SubjectId,
    [Range(0, 500)] int CorrectCount,
    [Range(0, 500)] int WrongCount,
    [Range(0, 500)] int BlankCount);

public sealed record MockExamSubjectResultDto(
    Guid SubjectId,
    string SubjectName,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    decimal NetScore);

public sealed record CreateMockExamRequest(
    ExamType ExamType,
    ScoreBranch ScoreBranch,
    [Required(ErrorMessage = "Deneme başlığı zorunludur."), StringLength(180, MinimumLength = 2)] string Title,
    [StringLength(120)] string? PublisherName,
    DateOnly ExamDate,
    [Range(1, 600)] int DurationMinutes,
    [StringLength(1000)] string? Notes,
    [Required, MinLength(1)] IReadOnlyList<MockExamSubjectInput> SubjectResults);

public sealed record MockExamDto(
    Guid Id,
    ExamType ExamType,
    ScoreBranch ScoreBranch,
    string Title,
    string? PublisherName,
    DateOnly ExamDate,
    int DurationMinutes,
    int TotalCorrect,
    int TotalWrong,
    int TotalBlank,
    decimal TotalNet,
    string? Notes,
    IReadOnlyList<MockExamSubjectResultDto> SubjectResults);

public sealed record MistakeEntryDto(
    Guid Id,
    Guid SubjectId,
    string SubjectName,
    Guid? TopicId,
    string? TopicName,
    Guid? MockExamId,
    Guid? ImageFileId,
    string Title,
    string? AnalysisNote,
    string? SourceName,
    int ReviewCount,
    bool IsResolved,
    DateTime NextReviewAtUtc);

public sealed record CreateMistakeRequest(
    [Required] Guid SubjectId,
    Guid? TopicId,
    Guid? MockExamId,
    [Required(ErrorMessage = "Hata başlığı zorunludur."), StringLength(200, MinimumLength = 2)] string Title,
    [StringLength(2000)] string? AnalysisNote,
    [StringLength(150)] string? SourceName);

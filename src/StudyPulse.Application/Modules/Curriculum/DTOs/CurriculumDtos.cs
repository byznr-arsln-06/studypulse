using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Curriculum.DTOs;

public sealed record TopicProgressItemDto(
    Guid Id,
    Guid SubjectId,
    Guid? ParentTopicId,
    string Name,
    int OrderIndex,
    int EstimatedMinutes,
    int DifficultyLevel,
    TopicStatus Status,
    int ConfidenceScore,
    string? PersonalSummary,
    DateTime? LastStudiedAtUtc);

public sealed record SubjectDto(
    Guid Id,
    ExamType ExamType,
    ScoreBranch? ScoreBranch,
    string Name,
    string ColorHex,
    int OrderIndex,
    bool IsSystemTemplate,
    IReadOnlyList<TopicProgressItemDto> Topics);

public sealed record CreateSubjectRequest(
    ExamType ExamType,
    ScoreBranch? ScoreBranch,
    [Required(ErrorMessage = "Ders adı zorunludur."), StringLength(120, MinimumLength = 2)] string Name,
    [StringLength(20)] string ColorHex);

public sealed record CreateTopicRequest(
    [Required] Guid SubjectId,
    Guid? ParentTopicId,
    [Required(ErrorMessage = "Konu adı zorunludur."), StringLength(200, MinimumLength = 2)] string Name,
    [Range(15, 600)] int EstimatedMinutes,
    [Range(1, 5)] int DifficultyLevel);

public sealed record UpdateTopicProgressRequest(
    TopicStatus Status,
    [Range(1, 5)] int ConfidenceScore,
    [StringLength(2000)] string? PersonalSummary);

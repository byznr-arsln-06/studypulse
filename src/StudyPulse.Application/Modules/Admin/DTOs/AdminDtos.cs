using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Admin.DTOs;

public sealed record AdminUserDto(
    Guid Id,
    string FullName,
    string Email,
    UserRole Role,
    bool IsActive,
    PlanCode ActivePlan,
    DateTime CreatedAtUtc);

public sealed record AdminSystemOverviewDto(
    int TotalUsers,
    int ActiveStudents,
    int ActiveCoaches,
    int ActiveRoomsCount,
    int ProSubscribersCount,
    int SystemSubjectsCount);

public sealed record CreateTemplateSubjectRequest(
    ExamType ExamType,
    ScoreBranch? ScoreBranch,
    [Required(ErrorMessage = "Şablon ders adı zorunludur."), StringLength(120, MinimumLength = 2)] string Name,
    [StringLength(20)] string ColorHex,
    [Range(0, 10000)] int OrderIndex);

public sealed record CreateTemplateTopicRequest(
    [Required] Guid SubjectId,
    [Required(ErrorMessage = "Şablon konu adı zorunludur."), StringLength(200, MinimumLength = 2)] string Name,
    [Range(0, 10000)] int OrderIndex,
    [Range(15, 600)] int EstimatedMinutes,
    [Range(1, 5)] int DifficultyLevel);

using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Planner.DTOs;

public sealed record StudyPlanItemDto(
    Guid Id,
    Guid? SubjectId,
    string? SubjectName,
    string? SubjectColorHex,
    Guid? TopicId,
    string? TopicName,
    Guid? AssignedTaskId,
    string Title,
    DateOnly PlannedDate,
    TimeOnly? PlannedStartTime,
    int PlannedMinutes,
    bool IsCompleted,
    DateOnly? CarriedOverFromDate);

public sealed record CreatePlanItemRequest(
    Guid? SubjectId,
    Guid? TopicId,
    [Required(ErrorMessage = "Plan başlığı zorunludur."), StringLength(200, MinimumLength = 2)] string Title,
    DateOnly PlannedDate,
    TimeOnly? PlannedStartTime,
    [Range(5, 720)] int PlannedMinutes);

public sealed record RescheduleUnfinishedRequest(
    DateOnly FromDate,
    DateOnly ToDate);

public sealed record StudySessionDto(
    Guid Id,
    Guid? SubjectId,
    string? SubjectName,
    Guid? TopicId,
    string? TopicName,
    Guid? StudyRoomId,
    StudySessionMode Mode,
    DateTime StartedAtUtc,
    DateTime? EndedAtUtc,
    int NetStudyMinutes,
    int BreakMinutes,
    int? FocusRating,
    string? SessionNote);

public sealed record StartSessionRequest(
    Guid? SubjectId,
    Guid? TopicId,
    Guid? StudyRoomId,
    StudySessionMode Mode);

public sealed record CompleteSessionRequest(
    [Range(1, 720)] int NetStudyMinutes,
    [Range(0, 600)] int BreakMinutes,
    [Range(1, 5)] int? FocusRating,
    [StringLength(1000)] string? SessionNote);

public sealed record LogManualSessionRequest(
    Guid? SubjectId,
    Guid? TopicId,
    StudySessionMode Mode,
    DateTime StartedAtUtc,
    [Range(1, 720)] int NetStudyMinutes,
    [Range(0, 600)] int BreakMinutes,
    [Range(1, 5)] int? FocusRating,
    [StringLength(1000)] string? SessionNote);

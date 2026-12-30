using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Coaching.DTOs;

public sealed record LinkStudentRequest([Required(ErrorMessage = "Öğrenci davet kodu zorunludur."), StringLength(20, MinimumLength = 4)] string StudentInviteCode);

public sealed record LinkedStudentSummaryDto(
    Guid LinkId,
    Guid StudentId,
    string StudentName,
    string StudentEmail,
    ExamType? TargetExam,
    ScoreBranch? ScoreBranch,
    LinkStatus Status,
    int CurrentStreakDays,
    int Last7DaysStudyMinutes,
    decimal? LatestMockNet);

public sealed record PendingLinkRequestDto(
    Guid LinkId,
    Guid RequesterId,
    string RequesterName,
    string RequesterRole,
    DateTime RequestedAtUtc);

public sealed record CreateAssignedTaskRequest(
    [Required] Guid StudentId,
    Guid? SubjectId,
    Guid? TopicId,
    [Required(ErrorMessage = "Görev başlığı zorunludur."), StringLength(200, MinimumLength = 2)] string Title,
    [StringLength(1000)] string? CoachNote,
    [Range(0, 2000)] int? TargetQuestionCount,
    [Range(5, 720)] int? TargetMinutes,
    DateTime DueDateUtc);

public sealed record AssignedTaskDto(
    Guid Id,
    Guid CoachId,
    string CoachName,
    Guid StudentId,
    string StudentName,
    Guid? SubjectId,
    string? SubjectName,
    Guid? TopicId,
    string? TopicName,
    string Title,
    string? CoachNote,
    int? TargetQuestionCount,
    int? TargetMinutes,
    DateTime DueDateUtc,
    AssignmentStatus Status,
    DateTime? CompletedAtUtc);

public sealed record ParentStudentOverviewDto(
    Guid StudentId,
    string StudentName,
    ExamType? TargetExam,
    int CurrentStreakDays,
    int TodayStudyMinutes,
    int WeeklyStudyMinutes,
    int WeeklyQuestionsSolved,
    int CompletedAssignmentsCount,
    int PendingAssignmentsCount,
    IReadOnlyList<RecentMockSummaryDto> RecentMocks);

public sealed record RecentMockSummaryDto(
    string Title,
    DateOnly ExamDate,
    decimal TotalNet);

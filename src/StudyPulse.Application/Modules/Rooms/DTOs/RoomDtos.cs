using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Rooms.DTOs;

public sealed record StudyRoomParticipantDto(
    Guid UserId,
    string FullName,
    RoomParticipantStatus Status,
    string? CurrentSubjectName,
    DateTime JoinedAtUtc);

public sealed record StudyRoomDto(
    Guid Id,
    Guid HostUserId,
    string HostName,
    string Name,
    string? Description,
    ExamType ExamType,
    bool IsPrivate,
    string? AccessCode,
    int MaxCapacity,
    int ActiveParticipantCount,
    int PomodoroMinutes,
    int BreakMinutes,
    bool IsActive,
    DateTime? TimerStartedAtUtc,
    bool IsBreakPhase,
    IReadOnlyList<StudyRoomParticipantDto> Participants);

public sealed record CreateStudyRoomRequest(
    [Required(ErrorMessage = "Oda adı zorunludur."), StringLength(120, MinimumLength = 2)] string Name,
    [StringLength(500)] string? Description,
    ExamType ExamType,
    bool IsPrivate,
    [Range(2, 50)] int MaxCapacity,
    [Range(10, 120)] int PomodoroMinutes,
    [Range(2, 30)] int BreakMinutes);

public sealed record JoinStudyRoomRequest(
    [StringLength(20)] string? AccessCode,
    [StringLength(120)] string? CurrentSubjectName);

public sealed record StudyRoomMessageDto(
    Guid Id,
    Guid StudyRoomId,
    Guid UserId,
    string SenderName,
    string Content,
    DateTime SentAtUtc);

public sealed record SendRoomMessageRequest([Required(ErrorMessage = "Mesaj içeriği boş olamaz."), StringLength(1000)] string Content);

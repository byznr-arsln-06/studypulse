using StudyPulse.Domain.Common;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Domain.Entities.Rooms;

public sealed class StudyRoom : BaseEntity
{
    public Guid HostUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ExamType ExamType { get; set; } = ExamType.Yks;
    public bool IsPrivate { get; set; }
    public string? AccessCode { get; set; }
    public int MaxCapacity { get; set; } = 12;
    public int PomodoroMinutes { get; set; } = 25;
    public int BreakMinutes { get; set; } = 5;
    public bool IsActive { get; set; } = true;
    public DateTime? TimerStartedAtUtc { get; set; }
    public bool IsBreakPhase { get; set; }

    public User HostUser { get; set; } = null!;
    public ICollection<StudyRoomParticipant> Participants { get; set; } = [];
}

public sealed class StudyRoomParticipant : BaseEntity
{
    public Guid StudyRoomId { get; set; }
    public Guid UserId { get; set; }
    public RoomParticipantStatus Status { get; set; } = RoomParticipantStatus.Studying;
    public string? CurrentSubjectName { get; set; }
    public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LeftAtUtc { get; set; }

    public StudyRoom StudyRoom { get; set; } = null!;
    public User User { get; set; } = null!;
}

public sealed class StudyRoomMessage : BaseEntity
{
    public Guid StudyRoomId { get; set; }
    public Guid UserId { get; set; }
    public string Content { get; set; } = string.Empty;

    public StudyRoom StudyRoom { get; set; } = null!;
    public User User { get; set; } = null!;
}

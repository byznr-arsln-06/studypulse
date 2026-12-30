using StudyPulse.Domain.Common;
using StudyPulse.Domain.Entities.Coaching;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Entities.Rooms;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Domain.Entities.Planner;

public sealed class StudyPlanItem : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? SubjectId { get; set; }
    public Guid? TopicId { get; set; }
    public Guid? AssignedTaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly PlannedDate { get; set; }
    public TimeOnly? PlannedStartTime { get; set; }
    public int PlannedMinutes { get; set; } = 45;
    public bool IsCompleted { get; set; }
    public DateOnly? CarriedOverFromDate { get; set; }

    public User User { get; set; } = null!;
    public Subject? Subject { get; set; }
    public Topic? Topic { get; set; }
    public AssignedTask? AssignedTask { get; set; }
}

public sealed class StudySession : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? SubjectId { get; set; }
    public Guid? TopicId { get; set; }
    public Guid? StudyRoomId { get; set; }
    public StudySessionMode Mode { get; set; } = StudySessionMode.Pomodoro;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public int NetStudyMinutes { get; set; }
    public int BreakMinutes { get; set; }
    public int? FocusRating { get; set; }
    public string? SessionNote { get; set; }

    public User User { get; set; } = null!;
    public Subject? Subject { get; set; }
    public Topic? Topic { get; set; }
    public StudyRoom? StudyRoom { get; set; }
}

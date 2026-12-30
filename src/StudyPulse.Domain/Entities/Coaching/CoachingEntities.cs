using StudyPulse.Domain.Common;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Domain.Entities.Coaching;

public sealed class CoachStudentLink : BaseEntity
{
    public Guid CoachId { get; set; }
    public Guid StudentId { get; set; }
    public LinkStatus Status { get; set; } = LinkStatus.Pending;

    public User Coach { get; set; } = null!;
    public User Student { get; set; } = null!;
}

public sealed class ParentStudentLink : BaseEntity
{
    public Guid ParentId { get; set; }
    public Guid StudentId { get; set; }
    public LinkStatus Status { get; set; } = LinkStatus.Pending;

    public User Parent { get; set; } = null!;
    public User Student { get; set; } = null!;
}

public sealed class AssignedTask : BaseEntity
{
    public Guid CoachId { get; set; }
    public Guid StudentId { get; set; }
    public Guid? SubjectId { get; set; }
    public Guid? TopicId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? CoachNote { get; set; }
    public int? TargetQuestionCount { get; set; }
    public int? TargetMinutes { get; set; }
    public DateTime DueDateUtc { get; set; }
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Assigned;
    public DateTime? CompletedAtUtc { get; set; }

    public User Coach { get; set; } = null!;
    public User Student { get; set; } = null!;
    public Subject? Subject { get; set; }
    public Topic? Topic { get; set; }
}

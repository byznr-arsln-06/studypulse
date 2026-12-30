using StudyPulse.Domain.Common;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Domain.Entities.Curriculum;

public sealed class Subject : BaseEntity
{
    public Guid? OwnerUserId { get; set; }
    public ExamType ExamType { get; set; }
    public ScoreBranch? ScoreBranch { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#2563EB";
    public int OrderIndex { get; set; }
    public bool IsSystemTemplate { get; set; }

    public User? OwnerUser { get; set; }
    public ICollection<Topic> Topics { get; set; } = [];
}

public sealed class Topic : BaseEntity
{
    public Guid SubjectId { get; set; }
    public Guid? ParentTopicId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public int EstimatedMinutes { get; set; } = 90;
    public int DifficultyLevel { get; set; } = 3;

    public Subject Subject { get; set; } = null!;
    public Topic? ParentTopic { get; set; }
}

public sealed class UserTopicProgress : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid TopicId { get; set; }
    public TopicStatus Status { get; set; } = TopicStatus.NotStarted;
    public int ConfidenceScore { get; set; } = 1;
    public string? PersonalSummary { get; set; }
    public DateTime? LastStudiedAtUtc { get; set; }

    public User User { get; set; } = null!;
    public Topic Topic { get; set; } = null!;
}

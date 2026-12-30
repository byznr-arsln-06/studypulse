using StudyPulse.Domain.Common;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Domain.Entities.Notes;

public sealed class StudyNote : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? SubjectId { get; set; }
    public Guid? TopicId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string MarkdownContent { get; set; } = string.Empty;
    public string? TagsCsv { get; set; }
    public bool IsPinned { get; set; }

    public User User { get; set; } = null!;
    public Subject? Subject { get; set; }
    public Topic? Topic { get; set; }
}

public sealed class StudyResource : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? SubjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public ResourceType Type { get; set; } = ResourceType.QuestionBank;
    public string? UrlOrLocation { get; set; }
    public int TotalUnits { get; set; }
    public int CompletedUnits { get; set; }

    public User User { get; set; } = null!;
    public Subject? Subject { get; set; }
}

public sealed class FileAttachment : BaseEntity
{
    public Guid OwnerUserId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    public User OwnerUser { get; set; } = null!;
}

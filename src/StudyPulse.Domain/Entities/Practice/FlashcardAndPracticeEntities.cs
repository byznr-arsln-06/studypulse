using StudyPulse.Domain.Common;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Entities.Notes;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Domain.Entities.Practice;

public sealed class FlashcardDeck : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? SubjectId { get; set; }
    public Guid? TopicId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public User User { get; set; } = null!;
    public Subject? Subject { get; set; }
    public Topic? Topic { get; set; }
    public ICollection<Flashcard> Cards { get; set; } = [];
}

public sealed class Flashcard : BaseEntity
{
    public Guid DeckId { get; set; }
    public string FrontText { get; set; } = string.Empty;
    public string BackText { get; set; } = string.Empty;
    public int RepetitionCount { get; set; }
    public double EaseFactor { get; set; } = 2.5;
    public int IntervalDays { get; set; }
    public DateTime NextReviewAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastReviewedAtUtc { get; set; }

    public FlashcardDeck Deck { get; set; } = null!;
}

public sealed class DailyPracticeLog : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid SubjectId { get; set; }
    public Guid? TopicId { get; set; }
    public DateOnly PracticeDate { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int BlankCount { get; set; }
    public decimal NetScore { get; set; }
    public string? SourceName { get; set; }

    public User User { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public Topic? Topic { get; set; }
}

public sealed class MockExam : BaseEntity
{
    public Guid UserId { get; set; }
    public ExamType ExamType { get; set; }
    public ScoreBranch ScoreBranch { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? PublisherName { get; set; }
    public DateOnly ExamDate { get; set; }
    public int DurationMinutes { get; set; }
    public int TotalCorrect { get; set; }
    public int TotalWrong { get; set; }
    public int TotalBlank { get; set; }
    public decimal TotalNet { get; set; }
    public string? Notes { get; set; }

    public User User { get; set; } = null!;
    public ICollection<MockExamSubjectResult> SubjectResults { get; set; } = [];
}

public sealed class MockExamSubjectResult : BaseEntity
{
    public Guid MockExamId { get; set; }
    public Guid SubjectId { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int BlankCount { get; set; }
    public decimal NetScore { get; set; }

    public MockExam MockExam { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
}

public sealed class MistakeEntry : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid SubjectId { get; set; }
    public Guid? TopicId { get; set; }
    public Guid? MockExamId { get; set; }
    public Guid? ImageFileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? AnalysisNote { get; set; }
    public string? SourceName { get; set; }
    public int ReviewCount { get; set; }
    public bool IsResolved { get; set; }
    public DateTime NextReviewAtUtc { get; set; } = DateTime.UtcNow.AddDays(1);

    public User User { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public Topic? Topic { get; set; }
    public MockExam? MockExam { get; set; }
    public FileAttachment? ImageFile { get; set; }
}

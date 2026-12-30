using StudyPulse.Domain.Common;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Domain.Entities.Identity;

public sealed class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Student;
    public bool IsActive { get; set; } = true;
    public string TimeZoneId { get; set; } = "Europe/Istanbul";
    public string? InviteCode { get; set; }

    public ExamProfile? ExamProfile { get; set; }
}

public sealed class ExamProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public ExamType TargetExam { get; set; } = ExamType.Yks;
    public ScoreBranch ScoreBranch { get; set; } = ScoreBranch.YksSay;
    public DateTime? ExamDateUtc { get; set; }
    public int DailyStudyGoalMinutes { get; set; } = 240;
    public int DailyQuestionGoal { get; set; } = 150;
    public decimal? TargetNet { get; set; }
    public decimal? TargetScore { get; set; }
    public string PreferredStudyStartTime { get; set; } = "09:00";

    public User User { get; set; } = null!;
}

public sealed class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }

    public User User { get; set; } = null!;
}

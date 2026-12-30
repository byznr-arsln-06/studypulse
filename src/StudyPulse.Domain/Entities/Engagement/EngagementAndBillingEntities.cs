using StudyPulse.Domain.Common;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Domain.Entities.Engagement;

public sealed class UserStats : BaseEntity
{
    public Guid UserId { get; set; }
    public int TotalXp { get; set; }
    public int CurrentStreakDays { get; set; }
    public int LongestStreakDays { get; set; }
    public DateOnly? LastStudyDate { get; set; }
    public int TotalStudyMinutes { get; set; }
    public int TotalQuestionsSolved { get; set; }

    public User User { get; set; } = null!;
}

public sealed class Badge : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int XpReward { get; set; }
}

public sealed class UserBadge : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid BadgeId { get; set; }
    public DateTime EarnedAtUtc { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Badge Badge { get; set; } = null!;
}

public sealed class Friendship : BaseEntity
{
    public Guid RequesterId { get; set; }
    public Guid AddresseeId { get; set; }
    public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending;

    public User Requester { get; set; } = null!;
    public User Addressee { get; set; } = null!;
}

public sealed class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }

    public User User { get; set; } = null!;
}

public sealed class AiUsageLog : BaseEntity
{
    public Guid UserId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public int PromptLength { get; set; }

    public User User { get; set; } = null!;
}

public sealed class SubscriptionPlan : BaseEntity
{
    public PlanCode Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal MonthlyPriceTry { get; set; }
    public int MaxPrivateRooms { get; set; }
    public int DailyAiLimit { get; set; }
    public int MaxStorageMb { get; set; }
}

public sealed class UserSubscription : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid SubscriptionPlanId { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EndsAtUtc { get; set; }
    public string? ExternalPaymentReference { get; set; }

    public User User { get; set; } = null!;
    public SubscriptionPlan SubscriptionPlan { get; set; } = null!;
}

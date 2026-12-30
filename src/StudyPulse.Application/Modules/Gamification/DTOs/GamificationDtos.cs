using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Gamification.DTOs;

public sealed record BadgeDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    int XpReward,
    bool IsEarned,
    DateTime? EarnedAtUtc);

public sealed record GamificationSummaryDto(
    int TotalXp,
    int Level,
    int CurrentStreakDays,
    int LongestStreakDays,
    int TotalStudyMinutes,
    int TotalQuestionsSolved,
    IReadOnlyList<BadgeDto> Badges);

public sealed record FriendDto(
    Guid FriendshipId,
    Guid FriendUserId,
    string FullName,
    FriendshipStatus Status,
    int CurrentStreakDays,
    int TotalXp);

public sealed record LeaderboardEntryDto(
    int Rank,
    Guid UserId,
    string FullName,
    int WeeklyStudyMinutes,
    int CurrentStreakDays,
    int TotalXp,
    bool IsCurrentUser);

public sealed record SendFriendRequest(
    [Required(ErrorMessage = "Arkadaş e-posta adresi zorunludur."), EmailAddress, StringLength(200)] string FriendEmail);

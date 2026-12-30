using StudyPulse.Application.Modules.Gamification.DTOs;

namespace StudyPulse.Application.Modules.Gamification.Interfaces;

public interface IGamificationService
{
    Task RecordStudyActivityAsync(Guid userId, int addedMinutes, int addedQuestions, int xpEarned, CancellationToken cancellationToken = default);
    Task<GamificationSummaryDto> GetSummaryAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface ISocialService
{
    Task<IReadOnlyList<FriendDto>> GetFriendsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<FriendDto> SendFriendRequestAsync(Guid userId, SendFriendRequest request, CancellationToken cancellationToken = default);
    Task RespondToFriendRequestAsync(Guid userId, Guid friendshipId, bool accept, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LeaderboardEntryDto>> GetWeeklyLeaderboardAsync(Guid userId, CancellationToken cancellationToken = default);
}

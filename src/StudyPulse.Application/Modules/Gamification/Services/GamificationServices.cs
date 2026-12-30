using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Gamification.DTOs;
using StudyPulse.Application.Modules.Gamification.Interfaces;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Gamification.Services;

public sealed class GamificationService : IGamificationService
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<GamificationService> _logger;

    public GamificationService(
        IAppDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        ILogger<GamificationService> logger)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task RecordStudyActivityAsync(
        Guid userId,
        int addedMinutes,
        int addedQuestions,
        int xpEarned,
        CancellationToken cancellationToken = default)
    {
        var stats = await _dbContext.UserStats
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

        if (stats is null)
        {
            stats = new UserStats { UserId = userId };
            _dbContext.UserStats.Add(stats);
        }

        var today = _dateTimeProvider.TodayUtc;
        UpdateStreak(stats, today);

        stats.TotalStudyMinutes += Math.Max(0, addedMinutes);
        stats.TotalQuestionsSolved += Math.Max(0, addedQuestions);
        stats.TotalXp += Math.Max(0, xpEarned);
        stats.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await AwardEligibleBadgesAsync(stats, cancellationToken);
    }

    public async Task<GamificationSummaryDto> GetSummaryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var stats = await _dbContext.UserStats
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? new UserStats { UserId = userId };

        var allBadges = await _dbContext.Badges
            .AsNoTracking()
            .OrderBy(b => b.XpReward)
            .ToListAsync(cancellationToken);

        var earnedMap = await _dbContext.UserBadges
            .AsNoTracking()
            .Where(ub => ub.UserId == userId)
            .ToDictionaryAsync(ub => ub.BadgeId, ub => ub.EarnedAtUtc, cancellationToken);

        var badges = allBadges.Select(b => new BadgeDto(
            b.Id,
            b.Code,
            b.Name,
            b.Description,
            b.XpReward,
            earnedMap.ContainsKey(b.Id),
            earnedMap.TryGetValue(b.Id, out var earnedAt) ? earnedAt : null)).ToList();

        var level = 1 + (stats.TotalXp / 250);
        return new GamificationSummaryDto(
            stats.TotalXp,
            level,
            stats.CurrentStreakDays,
            stats.LongestStreakDays,
            stats.TotalStudyMinutes,
            stats.TotalQuestionsSolved,
            badges);
    }

    private static void UpdateStreak(UserStats stats, DateOnly today)
    {
        if (stats.LastStudyDate == today)
        {
            return;
        }

        if (stats.LastStudyDate == today.AddDays(-1))
        {
            stats.CurrentStreakDays += 1;
        }
        else
        {
            stats.CurrentStreakDays = 1;
        }

        if (stats.CurrentStreakDays > stats.LongestStreakDays)
        {
            stats.LongestStreakDays = stats.CurrentStreakDays;
        }

        stats.LastStudyDate = today;
    }

    private async Task AwardEligibleBadgesAsync(UserStats stats, CancellationToken cancellationToken)
    {
        var earnedIds = await _dbContext.UserBadges
            .AsNoTracking()
            .Where(ub => ub.UserId == stats.UserId)
            .Select(ub => ub.BadgeId)
            .ToHashSetAsync(cancellationToken);

        var badges = await _dbContext.Badges
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var added = false;
        foreach (var badge in badges)
        {
            if (earnedIds.Contains(badge.Id) || !MeetsCondition(badge.Code, stats))
            {
                continue;
            }

            _dbContext.UserBadges.Add(new UserBadge
            {
                UserId = stats.UserId,
                BadgeId = badge.Id,
                EarnedAtUtc = _dateTimeProvider.UtcNow
            });
            stats.TotalXp += badge.XpReward;
            added = true;
            _logger.LogInformation("Rozet kazanıldı: {BadgeCode}, Kullanıcı: {UserId}", badge.Code, stats.UserId);
        }

        if (added)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static bool MeetsCondition(string code, UserStats stats) => code switch
    {
        "FIRST_STEP" => stats.TotalStudyMinutes >= 20 || stats.TotalQuestionsSolved >= 10,
        "STREAK_7" => stats.CurrentStreakDays >= 7,
        "MARATHON_600" => stats.TotalStudyMinutes >= 600,
        "SOLVER_500" => stats.TotalQuestionsSolved >= 500,
        _ => false
    };
}

public sealed class SocialService : ISocialService
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SocialService(IAppDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyList<FriendDto>> GetFriendsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var friendships = await _dbContext.Friendships
            .AsNoTracking()
            .Include(f => f.Requester)
            .Include(f => f.Addressee)
            .Where(f => (f.RequesterId == userId || f.AddresseeId == userId) && f.Status != FriendshipStatus.Declined)
            .ToListAsync(cancellationToken);

        var otherUserIds = friendships
            .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
            .Distinct()
            .ToList();

        var statsMap = await _dbContext.UserStats
            .AsNoTracking()
            .Where(s => otherUserIds.Contains(s.UserId))
            .ToDictionaryAsync(s => s.UserId, cancellationToken);

        return friendships.Select(f =>
        {
            var otherUser = f.RequesterId == userId ? f.Addressee : f.Requester;
            statsMap.TryGetValue(otherUser.Id, out var stat);
            return new FriendDto(
                f.Id,
                otherUser.Id,
                otherUser.FullName,
                f.Status,
                stat?.CurrentStreakDays ?? 0,
                stat?.TotalXp ?? 0);
        }).ToList();
    }

    public async Task<FriendDto> SendFriendRequestAsync(Guid userId, SendFriendRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FriendEmail))
        {
            throw new ValidationAppException("Arkadaş e-posta adresi zorunludur.");
        }

        var normalized = request.FriendEmail.Trim().ToLowerInvariant();
        var target = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalized, cancellationToken)
            ?? throw new NotFoundException("Belirtilen e-posta ile kullanıcı bulunamadı.");

        if (target.Id == userId)
        {
            throw new ValidationAppException("Kendinize arkadaşlık isteği gönderemezsiniz.");
        }

        var exists = await _dbContext.Friendships
            .AsNoTracking()
            .AnyAsync(f =>
                (f.RequesterId == userId && f.AddresseeId == target.Id) ||
                (f.RequesterId == target.Id && f.AddresseeId == userId), cancellationToken);

        if (exists)
        {
            throw new ConflictAppException("Bu kullanıcı ile zaten arkadaşlık kaydı mevcut.");
        }

        var friendship = new Friendship
        {
            RequesterId = userId,
            AddresseeId = target.Id,
            Status = FriendshipStatus.Pending
        };

        _dbContext.Friendships.Add(friendship);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var stats = await _dbContext.UserStats
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == target.Id, cancellationToken);

        return new FriendDto(
            friendship.Id,
            target.Id,
            target.FullName,
            friendship.Status,
            stats?.CurrentStreakDays ?? 0,
            stats?.TotalXp ?? 0);
    }

    public async Task RespondToFriendRequestAsync(Guid userId, Guid friendshipId, bool accept, CancellationToken cancellationToken = default)
    {
        var friendship = await _dbContext.Friendships
            .FirstOrDefaultAsync(f => f.Id == friendshipId && f.AddresseeId == userId, cancellationToken)
            ?? throw new NotFoundException("Arkadaşlık isteği bulunamadı.");

        friendship.Status = accept ? FriendshipStatus.Accepted : FriendshipStatus.Declined;
        friendship.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetWeeklyLeaderboardAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var weekStart = _dateTimeProvider.UtcNow.AddDays(-7);

        var friendIds = await _dbContext.Friendships
            .AsNoTracking()
            .Where(f => (f.RequesterId == userId || f.AddresseeId == userId) && f.Status == FriendshipStatus.Accepted)
            .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
            .ToListAsync(cancellationToken);

        var participantIds = friendIds.Append(userId).Distinct().ToList();

        var weeklyMinutes = await _dbContext.StudySessions
            .AsNoTracking()
            .Where(s => participantIds.Contains(s.UserId) && s.StartedAtUtc >= weekStart)
            .GroupBy(s => s.UserId)
            .Select(g => new { UserId = g.Key, Minutes = g.Sum(x => x.NetStudyMinutes) })
            .ToDictionaryAsync(x => x.UserId, x => x.Minutes, cancellationToken);

        var rows = await _dbContext.Users
            .AsNoTracking()
            .Where(u => participantIds.Contains(u.Id))
            .GroupJoin(
                _dbContext.UserStats.AsNoTracking(),
                u => u.Id,
                s => s.UserId,
                (u, stats) => new { u.Id, u.FullName, Stat = stats.FirstOrDefault() })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new
            {
                r.Id,
                r.FullName,
                WeeklyMinutes = weeklyMinutes.GetValueOrDefault(r.Id, 0),
                Streak = r.Stat?.CurrentStreakDays ?? 0,
                Xp = r.Stat?.TotalXp ?? 0
            })
            .OrderByDescending(x => x.WeeklyMinutes)
            .ThenByDescending(x => x.Xp)
            .Select((x, idx) => new LeaderboardEntryDto(
                idx + 1,
                x.Id,
                x.FullName,
                x.WeeklyMinutes,
                x.Streak,
                x.Xp,
                x.Id == userId))
            .ToList();
    }
}

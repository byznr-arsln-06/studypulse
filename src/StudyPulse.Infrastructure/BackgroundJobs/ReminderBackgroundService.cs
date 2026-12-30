using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Infrastructure.BackgroundJobs;

public sealed class ReminderBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReminderBackgroundService> _logger;

    public ReminderBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ReminderBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckDueFlashcardRemindersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hatırlatıcı arka plan görevinde hata oluştu.");
            }

            await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
        }
    }

    private async Task CheckDueFlashcardRemindersAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var dateTimeProvider = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();
        var now = dateTimeProvider.UtcNow;
        var todayStart = now.Date;

        var usersWithDueCards = await dbContext.Flashcards
            .AsNoTracking()
            .Where(c => c.NextReviewAtUtc <= now)
            .GroupBy(c => c.Deck.UserId)
            .Select(g => new { UserId = g.Key, DueCount = g.Count() })
            .ToListAsync(cancellationToken);

        if (usersWithDueCards.Count == 0)
        {
            return;
        }

        var userIds = usersWithDueCards.Select(x => x.UserId).ToList();
        var alreadyNotifiedIds = await dbContext.Notifications
            .AsNoTracking()
            .Where(n => userIds.Contains(n.UserId) && n.Type == NotificationType.FlashcardDue && n.CreatedAtUtc >= todayStart)
            .Select(n => n.UserId)
            .ToHashSetAsync(cancellationToken);

        foreach (var item in usersWithDueCards)
        {
            if (alreadyNotifiedIds.Contains(item.UserId))
            {
                continue;
            }

            dbContext.Notifications.Add(new Notification
            {
                UserId = item.UserId,
                Type = NotificationType.FlashcardDue,
                Title = "Tekrar Zamanı Gelen Bilgi Kartları",
                Message = $"Bugün tekrar etmeniz gereken {item.DueCount} bilgi kartı bekliyor."
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

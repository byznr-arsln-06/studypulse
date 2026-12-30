using Microsoft.EntityFrameworkCore;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Billing.Interfaces;

namespace StudyPulse.Application.Modules.Billing.Services;

public sealed class QuotaChecker : IQuotaChecker
{
    private readonly IAppDbContext _dbContext;
    private readonly IActivePlanResolver _planResolver;
    private readonly IDateTimeProvider _dateTimeProvider;

    public QuotaChecker(
        IAppDbContext dbContext,
        IActivePlanResolver planResolver,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _planResolver = planResolver;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task EnsureCanCreatePrivateRoomAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (plan, _) = await _planResolver.GetActivePlanAsync(userId, cancellationToken);
        var activePrivateCount = await _dbContext.StudyRooms
            .AsNoTracking()
            .CountAsync(r => r.HostUserId == userId && r.IsPrivate && r.IsActive, cancellationToken);

        if (activePrivateCount >= plan.MaxPrivateRooms)
        {
            throw new QuotaExceededException(
                $"Planınızın izin verdiği aktif özel oda sınırına ({plan.MaxPrivateRooms}) ulaştınız. Pro plana geçebilirsiniz.");
        }
    }

    public async Task EnsureCanUseAiAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (plan, _) = await _planResolver.GetActivePlanAsync(userId, cancellationToken);
        var todayStart = _dateTimeProvider.UtcNow.Date;

        var usedToday = await _dbContext.AiUsageLogs
            .AsNoTracking()
            .CountAsync(a => a.UserId == userId && a.CreatedAtUtc >= todayStart, cancellationToken);

        if (usedToday >= plan.DailyAiLimit)
        {
            throw new QuotaExceededException(
                $"Günlük yapay zeka kullanım hakkınız ({plan.DailyAiLimit}) doldu. Pro plan ile limitinizi artırabilirsiniz.");
        }
    }

    public async Task EnsureCanUploadFileAsync(Guid userId, long newFileBytes, CancellationToken cancellationToken = default)
    {
        var (plan, _) = await _planResolver.GetActivePlanAsync(userId, cancellationToken);
        var usedBytes = await _dbContext.FileAttachments
            .AsNoTracking()
            .Where(f => f.OwnerUserId == userId)
            .SumAsync(f => (long?)f.SizeBytes, cancellationToken) ?? 0L;

        var maxBytes = plan.MaxStorageMb * 1024L * 1024L;
        if (usedBytes + newFileBytes > maxBytes)
        {
            throw new QuotaExceededException(
                $"Dosya depolama sınırınız ({plan.MaxStorageMb} MB) aşıldı.");
        }
    }
}

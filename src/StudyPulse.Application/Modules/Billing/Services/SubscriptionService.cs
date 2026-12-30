using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Billing.DTOs;
using StudyPulse.Application.Modules.Billing.Interfaces;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Billing.Services;

public sealed class SubscriptionService : ISubscriptionService
{
    private readonly IAppDbContext _dbContext;
    private readonly IActivePlanResolver _planResolver;
    private readonly IPaymentService _paymentService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(
        IAppDbContext dbContext,
        IActivePlanResolver planResolver,
        IPaymentService paymentService,
        IDateTimeProvider dateTimeProvider,
        ILogger<SubscriptionService> logger)
    {
        _dbContext = dbContext;
        _planResolver = planResolver;
        _paymentService = paymentService;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.MonthlyPriceTry)
            .Select(p => new SubscriptionPlanDto(
                p.Id,
                p.Code,
                p.Name,
                p.MonthlyPriceTry,
                p.MaxPrivateRooms,
                p.DailyAiLimit,
                p.MaxStorageMb))
            .ToListAsync(cancellationToken);
    }

    public async Task<CurrentSubscriptionDto> GetCurrentSubscriptionAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var (plan, activeSub) = await _planResolver.GetActivePlanAsync(userId, cancellationToken);

        var todayStart = _dateTimeProvider.UtcNow.Date;
        var todayAiUsed = await _dbContext.AiUsageLogs
            .AsNoTracking()
            .CountAsync(a => a.UserId == userId && a.CreatedAtUtc >= todayStart, cancellationToken);

        var usedBytes = await _dbContext.FileAttachments
            .AsNoTracking()
            .Where(f => f.OwnerUserId == userId)
            .SumAsync(f => (long?)f.SizeBytes, cancellationToken) ?? 0L;

        return new CurrentSubscriptionDto(
            plan.Code,
            plan.Name,
            activeSub?.Status ?? SubscriptionStatus.Active,
            activeSub?.StartsAtUtc ?? _dateTimeProvider.UtcNow,
            activeSub?.EndsAtUtc,
            plan.MaxPrivateRooms,
            plan.DailyAiLimit,
            plan.MaxStorageMb,
            todayAiUsed,
            usedBytes);
    }

    public async Task<CurrentSubscriptionDto> UpgradePlanAsync(Guid userId, UpgradeSubscriptionRequest request, CancellationToken cancellationToken = default)
    {
        var targetPlan = await _dbContext.SubscriptionPlans
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == request.TargetPlan, cancellationToken)
            ?? throw new NotFoundException("Seçilen abonelik planı bulunamadı.");

        if (targetPlan.MonthlyPriceTry > 0m)
        {
            var payment = await _paymentService.ChargeSubscriptionAsync(
                userId, targetPlan.Code, targetPlan.MonthlyPriceTry, request.MockCardLast4, cancellationToken);

            if (!payment.Success)
            {
                throw new ValidationAppException(payment.Message);
            }

            await SwitchSubscriptionAsync(userId, targetPlan.Id, payment.TransactionReference, _dateTimeProvider.UtcNow.AddMonths(1), cancellationToken);
        }
        else
        {
            await SwitchSubscriptionAsync(userId, targetPlan.Id, null, null, cancellationToken);
        }

        _logger.LogInformation("Kullanıcı abonelik planını güncelledi: {UserId}, Plan: {PlanCode}", userId, targetPlan.Code);
        return await GetCurrentSubscriptionAsync(userId, cancellationToken);
    }

    public async Task<CurrentSubscriptionDto> CancelToFreeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var freePlan = await _dbContext.SubscriptionPlans
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == PlanCode.Free, cancellationToken)
            ?? throw new NotFoundException("Ücretsiz temel plan bulunamadı.");

        await SwitchSubscriptionAsync(userId, freePlan.Id, null, null, cancellationToken);
        _logger.LogInformation("Kullanıcı aboneliği Free plana düşürüldü: {UserId}", userId);

        return await GetCurrentSubscriptionAsync(userId, cancellationToken);
    }

    private async Task SwitchSubscriptionAsync(
        Guid userId,
        Guid newPlanId,
        string? paymentReference,
        DateTime? endsAtUtc,
        CancellationToken cancellationToken)
    {
        var existingActive = await _dbContext.UserSubscriptions
            .Where(s => s.UserId == userId && s.Status == SubscriptionStatus.Active)
            .ToListAsync(cancellationToken);

        var now = _dateTimeProvider.UtcNow;
        foreach (var item in existingActive)
        {
            item.Status = SubscriptionStatus.Cancelled;
            item.UpdatedAtUtc = now;
        }

        _dbContext.UserSubscriptions.Add(new UserSubscription
        {
            UserId = userId,
            SubscriptionPlanId = newPlanId,
            Status = SubscriptionStatus.Active,
            StartsAtUtc = now,
            EndsAtUtc = endsAtUtc,
            ExternalPaymentReference = paymentReference
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

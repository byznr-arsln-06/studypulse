using Microsoft.EntityFrameworkCore;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Billing.Services;

public interface IActivePlanResolver
{
    Task<(SubscriptionPlan Plan, UserSubscription? Subscription)> GetActivePlanAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

public sealed class ActivePlanResolver : IActivePlanResolver
{
    private readonly IAppDbContext _dbContext;

    public ActivePlanResolver(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(SubscriptionPlan Plan, UserSubscription? Subscription)> GetActivePlanAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var activeSub = await _dbContext.UserSubscriptions
            .AsNoTracking()
            .Include(s => s.SubscriptionPlan)
            .Where(s => s.UserId == userId && s.Status == SubscriptionStatus.Active)
            .OrderByDescending(s => s.StartsAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (activeSub is not null)
        {
            return (activeSub.SubscriptionPlan, activeSub);
        }

        var freePlan = await _dbContext.SubscriptionPlans
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == PlanCode.Free, cancellationToken)
            ?? throw new NotFoundException("Ücretsiz temel plan tanımı bulunamadı.");

        return (freePlan, null);
    }
}

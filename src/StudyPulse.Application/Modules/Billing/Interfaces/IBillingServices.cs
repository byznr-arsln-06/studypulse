using StudyPulse.Application.Modules.Billing.DTOs;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Billing.Interfaces;

public interface ISubscriptionService
{
    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(CancellationToken cancellationToken = default);
    Task<CurrentSubscriptionDto> GetCurrentSubscriptionAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<CurrentSubscriptionDto> UpgradePlanAsync(Guid userId, UpgradeSubscriptionRequest request, CancellationToken cancellationToken = default);
    Task<CurrentSubscriptionDto> CancelToFreeAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IQuotaChecker
{
    Task EnsureCanCreatePrivateRoomAsync(Guid userId, CancellationToken cancellationToken = default);
    Task EnsureCanUseAiAsync(Guid userId, CancellationToken cancellationToken = default);
    Task EnsureCanUploadFileAsync(Guid userId, long newFileBytes, CancellationToken cancellationToken = default);
}

public interface IPaymentService
{
    Task<PaymentCheckoutResult> ChargeSubscriptionAsync(
        Guid userId,
        PlanCode targetPlan,
        decimal amountTry,
        string? mockCardLast4,
        CancellationToken cancellationToken = default);
}

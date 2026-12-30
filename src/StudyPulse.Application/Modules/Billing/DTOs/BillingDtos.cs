using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Billing.DTOs;

public sealed record SubscriptionPlanDto(
    Guid Id,
    PlanCode Code,
    string Name,
    decimal MonthlyPriceTry,
    int MaxPrivateRooms,
    int DailyAiLimit,
    int MaxStorageMb);

public sealed record CurrentSubscriptionDto(
    PlanCode PlanCode,
    string PlanName,
    SubscriptionStatus Status,
    DateTime StartsAtUtc,
    DateTime? EndsAtUtc,
    int MaxPrivateRooms,
    int DailyAiLimit,
    int MaxStorageMb,
    int TodayAiUsed,
    long UsedStorageBytes);

public sealed record UpgradeSubscriptionRequest(
    [EnumDataType(typeof(PlanCode))] PlanCode TargetPlan,
    [StringLength(4)] string? MockCardLast4);

public sealed record PaymentCheckoutResult(
    bool Success,
    string TransactionReference,
    string Message);

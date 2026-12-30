using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Planner.DTOs;
using StudyPulse.Application.Modules.Planner.Interfaces;
using StudyPulse.Domain.Entities.Planner;

namespace StudyPulse.Application.Modules.Planner.Services;

public sealed class PlannerService : IPlannerService
{
    private readonly IAppDbContext _dbContext;
    private readonly IEntityAccessValidator _accessValidator;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<PlannerService> _logger;

    public PlannerService(
        IAppDbContext dbContext,
        IEntityAccessValidator accessValidator,
        IDateTimeProvider dateTimeProvider,
        ILogger<PlannerService> logger)
    {
        _dbContext = dbContext;
        _accessValidator = accessValidator;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StudyPlanItemDto>> GetPlanRangeAsync(
        Guid userId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default)
    {
        if (endDate < startDate)
        {
            throw new ValidationAppException("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        return await _dbContext.StudyPlanItems
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.PlannedDate >= startDate && p.PlannedDate <= endDate)
            .OrderBy(p => p.PlannedDate)
            .ThenBy(p => p.PlannedStartTime)
            .Select(p => new StudyPlanItemDto(
                p.Id,
                p.SubjectId,
                p.Subject != null ? p.Subject.Name : null,
                p.Subject != null ? p.Subject.ColorHex : null,
                p.TopicId,
                p.Topic != null ? p.Topic.Name : null,
                p.AssignedTaskId,
                p.Title,
                p.PlannedDate,
                p.PlannedStartTime,
                p.PlannedMinutes,
                p.IsCompleted,
                p.CarriedOverFromDate))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudyPlanItemDto> CreatePlanItemAsync(
        Guid userId,
        CreatePlanItemRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Plan başlığı zorunludur.");
        }

        if (request.PlannedMinutes is < 5 or > 720)
        {
            throw new ValidationAppException("Planlanan süre 5 ile 720 dakika arasında olmalıdır.");
        }

        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(userId, request.TopicId, request.SubjectId, cancellationToken);

        var item = new StudyPlanItem
        {
            UserId = userId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            Title = request.Title.Trim(),
            PlannedDate = request.PlannedDate,
            PlannedStartTime = request.PlannedStartTime,
            PlannedMinutes = request.PlannedMinutes
        };

        _dbContext.StudyPlanItems.Add(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Çalışma planı eklendi: {PlanId}, Kullanıcı: {UserId}", item.Id, userId);

        return await GetSingleDtoAsync(item.Id, cancellationToken);
    }

    public async Task<StudyPlanItemDto> ToggleCompleteAsync(
        Guid userId,
        Guid planItemId,
        CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.StudyPlanItems
            .FirstOrDefaultAsync(p => p.Id == planItemId && p.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Plan maddesi bulunamadı.");

        item.IsCompleted = !item.IsCompleted;
        item.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetSingleDtoAsync(item.Id, cancellationToken);
    }

    public async Task<int> RescheduleUnfinishedAsync(
        Guid userId,
        RescheduleUnfinishedRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.ToDate <= request.FromDate)
        {
            throw new ValidationAppException("Hedef tarih kaynak tarihten sonra olmalıdır.");
        }

        var unfinishedItems = await _dbContext.StudyPlanItems
            .Where(p => p.UserId == userId && p.PlannedDate == request.FromDate && !p.IsCompleted)
            .ToListAsync(cancellationToken);

        if (unfinishedItems.Count == 0)
        {
            return 0;
        }

        var now = _dateTimeProvider.UtcNow;
        foreach (var item in unfinishedItems)
        {
            item.CarriedOverFromDate ??= item.PlannedDate;
            item.PlannedDate = request.ToDate;
            item.UpdatedAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Tamamlanmayan {Count} plan aktarıldı: {UserId}", unfinishedItems.Count, userId);
        return unfinishedItems.Count;
    }

    public async Task DeletePlanItemAsync(Guid userId, Guid planItemId, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.StudyPlanItems
            .FirstOrDefaultAsync(p => p.Id == planItemId && p.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Plan maddesi bulunamadı.");

        _dbContext.StudyPlanItems.Remove(item);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<StudyPlanItemDto> GetSingleDtoAsync(Guid planItemId, CancellationToken cancellationToken)
    {
        return await _dbContext.StudyPlanItems
            .AsNoTracking()
            .Where(p => p.Id == planItemId)
            .Select(p => new StudyPlanItemDto(
                p.Id,
                p.SubjectId,
                p.Subject != null ? p.Subject.Name : null,
                p.Subject != null ? p.Subject.ColorHex : null,
                p.TopicId,
                p.Topic != null ? p.Topic.Name : null,
                p.AssignedTaskId,
                p.Title,
                p.PlannedDate,
                p.PlannedStartTime,
                p.PlannedMinutes,
                p.IsCompleted,
                p.CarriedOverFromDate))
            .FirstAsync(cancellationToken);
    }
}

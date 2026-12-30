using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Admin.DTOs;
using StudyPulse.Application.Modules.Admin.Interfaces;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Admin.Services;

public sealed class AdminService : IAdminService
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<AdminService> _logger;

    public AdminService(
        IAppDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        ILogger<AdminService> logger)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<AdminSystemOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var totalUsers = await _dbContext.Users.AsNoTracking().CountAsync(cancellationToken);
        var activeStudents = await _dbContext.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.Student && u.IsActive, cancellationToken);
        var activeCoaches = await _dbContext.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.Coach && u.IsActive, cancellationToken);
        var activeRooms = await _dbContext.StudyRooms.AsNoTracking().CountAsync(r => r.IsActive, cancellationToken);
        var proSubs = await _dbContext.UserSubscriptions.AsNoTracking()
            .CountAsync(s => s.Status == SubscriptionStatus.Active && s.SubscriptionPlan.Code == PlanCode.Pro, cancellationToken);
        var templateSubjects = await _dbContext.Subjects.AsNoTracking().CountAsync(s => s.IsSystemTemplate, cancellationToken);

        return new AdminSystemOverviewDto(totalUsers, activeStudents, activeCoaches, activeRooms, proSubs, templateSubjects);
    }

    public async Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _dbContext.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAtUtc)
            .Take(200)
            .Select(u => new { u.Id, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAtUtc })
            .ToListAsync(cancellationToken);

        var userIds = users.Select(u => u.Id).ToList();
        var activePlans = await _dbContext.UserSubscriptions
            .AsNoTracking()
            .Where(s => userIds.Contains(s.UserId) && s.Status == SubscriptionStatus.Active)
            .Select(s => new { s.UserId, s.SubscriptionPlan.Code })
            .ToListAsync(cancellationToken);

        var planMap = activePlans
            .GroupBy(p => p.UserId)
            .ToDictionary(g => g.Key, g => g.First().Code);

        return users.Select(u => new AdminUserDto(
            u.Id,
            u.FullName,
            u.Email,
            u.Role,
            u.IsActive,
            planMap.GetValueOrDefault(u.Id, PlanCode.Free),
            u.CreatedAtUtc)).ToList();
    }

    public async Task ToggleUserActiveAsync(Guid adminUserId, Guid targetUserId, CancellationToken cancellationToken = default)
    {
        if (adminUserId == targetUserId)
        {
            throw new ValidationAppException("Kendi admin hesabınızı pasifleştiremezsiniz.");
        }

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı bulunamadı.");

        user.IsActive = !user.IsActive;
        user.UpdatedAtUtc = _dateTimeProvider.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Admin kullanıcı durumunu değiştirdi: {TargetUserId}, Aktif: {IsActive}", targetUserId, user.IsActive);
    }

    public async Task<Guid> CreateTemplateSubjectAsync(CreateTemplateSubjectRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationAppException("Ders adı zorunludur.");
        }

        var subject = new Subject
        {
            OwnerUserId = null,
            ExamType = request.ExamType,
            ScoreBranch = request.ScoreBranch,
            Name = request.Name.Trim(),
            ColorHex = string.IsNullOrWhiteSpace(request.ColorHex) ? "#2563EB" : request.ColorHex.Trim(),
            OrderIndex = request.OrderIndex,
            IsSystemTemplate = true
        };

        _dbContext.Subjects.Add(subject);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return subject.Id;
    }

    public async Task<Guid> CreateTemplateTopicAsync(CreateTemplateTopicRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationAppException("Konu adı zorunludur.");
        }

        var subjectExists = await _dbContext.Subjects
            .AsNoTracking()
            .AnyAsync(s => s.Id == request.SubjectId && s.IsSystemTemplate, cancellationToken);

        if (!subjectExists)
        {
            throw new NotFoundException("Sistem şablon dersi bulunamadı.");
        }

        var topic = new Topic
        {
            SubjectId = request.SubjectId,
            Name = request.Name.Trim(),
            OrderIndex = request.OrderIndex,
            EstimatedMinutes = Math.Clamp(request.EstimatedMinutes, 15, 600),
            DifficultyLevel = Math.Clamp(request.DifficultyLevel, 1, 5)
        };

        _dbContext.Topics.Add(topic);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return topic.Id;
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Gamification.Interfaces;
using StudyPulse.Application.Modules.Planner.DTOs;
using StudyPulse.Application.Modules.Planner.Interfaces;
using StudyPulse.Domain.Entities.Planner;

namespace StudyPulse.Application.Modules.Planner.Services;

public sealed class StudySessionService : IStudySessionService
{
    private readonly IAppDbContext _dbContext;
    private readonly IEntityAccessValidator _accessValidator;
    private readonly IGamificationService _gamificationService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<StudySessionService> _logger;

    public StudySessionService(
        IAppDbContext dbContext,
        IEntityAccessValidator accessValidator,
        IGamificationService gamificationService,
        IDateTimeProvider dateTimeProvider,
        ILogger<StudySessionService> logger)
    {
        _dbContext = dbContext;
        _accessValidator = accessValidator;
        _gamificationService = gamificationService;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<StudySessionDto> StartSessionAsync(
        Guid userId,
        StartSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(userId, request.TopicId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureActiveRoomParticipantAsync(userId, request.StudyRoomId, cancellationToken);
        var session = new StudySession
        {
            UserId = userId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            StudyRoomId = request.StudyRoomId,
            Mode = request.Mode,
            StartedAtUtc = _dateTimeProvider.UtcNow
        };

        _dbContext.StudySessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Çalışma oturumu başlatıldı: {SessionId}, Kullanıcı: {UserId}", session.Id, userId);

        return await GetSessionDtoAsync(session.Id, cancellationToken);
    }

    public async Task<StudySessionDto> CompleteSessionAsync(
        Guid userId,
        Guid sessionId,
        CompleteSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.NetStudyMinutes is < 1 or > 720)
        {
            throw new ValidationAppException("Net çalışma süresi 1 ile 720 dakika arasında olmalıdır.");
        }

        var session = await _dbContext.StudySessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Çalışma oturumu bulunamadı.");

        if (session.EndedAtUtc is not null)
        {
            throw new ConflictAppException("Bu çalışma oturumu zaten tamamlanmış.");
        }

        session.EndedAtUtc = _dateTimeProvider.UtcNow;
        session.NetStudyMinutes = request.NetStudyMinutes;
        session.BreakMinutes = Math.Max(0, request.BreakMinutes);
        session.FocusRating = request.FocusRating.HasValue ? Math.Clamp(request.FocusRating.Value, 1, 5) : null;
        session.SessionNote = request.SessionNote?.Trim();
        session.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var earnedXp = Math.Max(5, request.NetStudyMinutes / 2);
        await _gamificationService.RecordStudyActivityAsync(userId, request.NetStudyMinutes, 0, earnedXp, cancellationToken);

        _logger.LogInformation("Çalışma oturumu tamamlandı: {SessionId}, Dakika: {Minutes}", sessionId, request.NetStudyMinutes);
        return await GetSessionDtoAsync(session.Id, cancellationToken);
    }

    public async Task<StudySessionDto> LogManualSessionAsync(
        Guid userId,
        LogManualSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.NetStudyMinutes is < 1 or > 720)
        {
            throw new ValidationAppException("Net çalışma süresi 1 ile 720 dakika arasında olmalıdır.");
        }

        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(userId, request.TopicId, request.SubjectId, cancellationToken);

        var startedAtUtc = request.StartedAtUtc.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(request.StartedAtUtc, DateTimeKind.Utc)
            : request.StartedAtUtc.ToUniversalTime();

        var session = new StudySession
        {
            UserId = userId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            Mode = request.Mode,
            StartedAtUtc = startedAtUtc,
            EndedAtUtc = startedAtUtc.AddMinutes(request.NetStudyMinutes + Math.Max(0, request.BreakMinutes)),
            NetStudyMinutes = request.NetStudyMinutes,
            BreakMinutes = Math.Max(0, request.BreakMinutes),
            FocusRating = request.FocusRating.HasValue ? Math.Clamp(request.FocusRating.Value, 1, 5) : null,
            SessionNote = request.SessionNote?.Trim()
        };

        _dbContext.StudySessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var earnedXp = Math.Max(5, request.NetStudyMinutes / 2);
        await _gamificationService.RecordStudyActivityAsync(userId, request.NetStudyMinutes, 0, earnedXp, cancellationToken);

        _logger.LogInformation("Manuel çalışma oturumu kaydedildi: {SessionId}, Kullanıcı: {UserId}", session.Id, userId);
        return await GetSessionDtoAsync(session.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<StudySessionDto>> GetRecentSessionsAsync(
        Guid userId,
        int days = 14,
        CancellationToken cancellationToken = default)
    {
        var cutoff = _dateTimeProvider.UtcNow.AddDays(-Math.Clamp(days, 1, 90));

        return await _dbContext.StudySessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.StartedAtUtc >= cutoff)
            .OrderByDescending(s => s.StartedAtUtc)
            .Select(s => new StudySessionDto(
                s.Id,
                s.SubjectId,
                s.Subject != null ? s.Subject.Name : null,
                s.TopicId,
                s.Topic != null ? s.Topic.Name : null,
                s.StudyRoomId,
                s.Mode,
                s.StartedAtUtc,
                s.EndedAtUtc,
                s.NetStudyMinutes,
                s.BreakMinutes,
                s.FocusRating,
                s.SessionNote))
            .ToListAsync(cancellationToken);
    }

    private async Task<StudySessionDto> GetSessionDtoAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        return await _dbContext.StudySessions
            .AsNoTracking()
            .Where(s => s.Id == sessionId)
            .Select(s => new StudySessionDto(
                s.Id,
                s.SubjectId,
                s.Subject != null ? s.Subject.Name : null,
                s.TopicId,
                s.Topic != null ? s.Topic.Name : null,
                s.StudyRoomId,
                s.Mode,
                s.StartedAtUtc,
                s.EndedAtUtc,
                s.NetStudyMinutes,
                s.BreakMinutes,
                s.FocusRating,
                s.SessionNote))
            .FirstAsync(cancellationToken);
    }
}

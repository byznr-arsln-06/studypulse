using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Identity.DTOs;
using StudyPulse.Application.Modules.Identity.Interfaces;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Identity.Services;

public sealed class ProfileService : IProfileService
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<ProfileService> _logger;

    public ProfileService(
        IAppDbContext dbContext,
        IDateTimeProvider dateTimeProvider,
        ILogger<ProfileService> logger)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<ProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(u => u.ExamProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı bulunamadı.");

        return MapToDto(user);
    }

    public async Task<ProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new ValidationAppException("Ad soyad boş bırakılamaz.");
        }

        var user = await _dbContext.Users
            .Include(u => u.ExamProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı bulunamadı.");

        user.FullName = request.FullName.Trim();
        user.TimeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId) ? "Europe/Istanbul" : request.TimeZoneId.Trim();
        user.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Kullanıcı profili güncellendi: {UserId}", userId);

        return MapToDto(user);
    }

    public async Task<ExamProfileDto> UpdateExamProfileAsync(Guid userId, UpdateExamProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (request.DailyStudyGoalMinutes is < 15 or > 960)
        {
            throw new ValidationAppException("Günlük çalışma hedefi 15 ile 960 dakika arasında olmalıdır.");
        }

        if (request.DailyQuestionGoal is < 0 or > 2000)
        {
            throw new ValidationAppException("Günlük soru hedefi 0 ile 2000 arasında olmalıdır.");
        }

        var profile = await _dbContext.ExamProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile is null)
        {
            profile = new ExamProfile { UserId = userId };
            _dbContext.ExamProfiles.Add(profile);
        }

        profile.TargetExam = request.TargetExam;
        profile.ScoreBranch = request.ScoreBranch;
        profile.ExamDateUtc = request.ExamDateUtc.HasValue
            ? (request.ExamDateUtc.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(request.ExamDateUtc.Value, DateTimeKind.Utc)
                : request.ExamDateUtc.Value.ToUniversalTime())
            : null;
        profile.DailyStudyGoalMinutes = request.DailyStudyGoalMinutes;
        profile.DailyQuestionGoal = request.DailyQuestionGoal;
        profile.TargetNet = request.TargetNet;
        profile.TargetScore = request.TargetScore;
        profile.PreferredStudyStartTime = string.IsNullOrWhiteSpace(request.PreferredStudyStartTime)
            ? "09:00"
            : request.PreferredStudyStartTime.Trim();
        profile.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Sınav profili güncellendi: {UserId}, Sınav: {TargetExam}", userId, profile.TargetExam);

        return MapExamProfile(profile);
    }

    public async Task<string> RegenerateInviteCodeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Kullanıcı bulunamadı.");

        if (user.Role != UserRole.Student)
        {
            throw new ForbiddenException("Davet kodu yalnızca öğrenci hesapları için oluşturulur.");
        }

        user.InviteCode = CodeGenerator.GenerateCode(6, "SP-");
        user.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Öğrenci davet kodu yenilendi: {UserId}", userId);
        return user.InviteCode;
    }

    private static ProfileDto MapToDto(User user) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            user.TimeZoneId,
            user.InviteCode,
            user.ExamProfile is null ? null : MapExamProfile(user.ExamProfile));

    private static ExamProfileDto MapExamProfile(ExamProfile p) =>
        new(
            p.TargetExam,
            p.ScoreBranch,
            p.ExamDateUtc,
            p.DailyStudyGoalMinutes,
            p.DailyQuestionGoal,
            p.TargetNet,
            p.TargetScore,
            p.PreferredStudyStartTime);
}

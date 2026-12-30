using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Common.Models;
using StudyPulse.Application.Modules.Billing.Interfaces;
using StudyPulse.Application.Modules.Gamification.Interfaces;
using StudyPulse.Application.Modules.Practice.DTOs;
using StudyPulse.Application.Modules.Practice.Interfaces;
using StudyPulse.Domain.Entities.Practice;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Practice.Services;

public sealed class NetCalculator : INetCalculator
{
    public decimal CalculateNet(int correct, int wrong)
    {
        if (correct < 0 || wrong < 0)
        {
            throw new ValidationAppException("Doğru ve yanlış sayıları negatif olamaz.");
        }

        return Math.Round(correct - (wrong / 4.0m), 2, MidpointRounding.AwayFromZero);
    }
}

public sealed class PracticeService : IPracticeService
{
    private readonly IAppDbContext _dbContext;
    private readonly IEntityAccessValidator _accessValidator;
    private readonly INetCalculator _netCalculator;
    private readonly IGamificationService _gamificationService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<PracticeService> _logger;

    public PracticeService(
        IAppDbContext dbContext,
        IEntityAccessValidator accessValidator,
        INetCalculator netCalculator,
        IGamificationService gamificationService,
        IDateTimeProvider dateTimeProvider,
        ILogger<PracticeService> logger)
    {
        _dbContext = dbContext;
        _accessValidator = accessValidator;
        _netCalculator = netCalculator;
        _gamificationService = gamificationService;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<DailyPracticeLogDto> LogDailyPracticeAsync(
        Guid userId,
        LogDailyPracticeRequest request,
        CancellationToken cancellationToken = default)
    {
        var totalQuestions = ValidateDailyPracticeRequest(request);
        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(userId, request.TopicId, request.SubjectId, cancellationToken);

        var netScore = _netCalculator.CalculateNet(request.CorrectCount, request.WrongCount);
        var log = new DailyPracticeLog
        {
            UserId = userId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            PracticeDate = request.PracticeDate,
            CorrectCount = request.CorrectCount,
            WrongCount = request.WrongCount,
            BlankCount = request.BlankCount,
            NetScore = netScore,
            SourceName = request.SourceName?.Trim()
        };

        _dbContext.DailyPracticeLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _gamificationService.RecordStudyActivityAsync(userId, 0, totalQuestions, Math.Max(5, totalQuestions / 5), cancellationToken);
        _logger.LogInformation("Günlük soru çözümü kaydedildi: {LogId}, Net: {Net}", log.Id, netScore);

        return await GetDailyLogDtoAsync(log.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<DailyPracticeLogDto>> GetDailyLogsAsync(
        Guid userId,
        int days = 30,
        CancellationToken cancellationToken = default)
    {
        var startDate = _dateTimeProvider.TodayUtc.AddDays(-Math.Clamp(days, 1, 180));

        return await _dbContext.DailyPracticeLogs
            .AsNoTracking()
            .Where(l => l.UserId == userId && l.PracticeDate >= startDate)
            .OrderByDescending(l => l.PracticeDate)
            .ThenByDescending(l => l.CreatedAtUtc)
            .Select(l => new DailyPracticeLogDto(
                l.Id,
                l.SubjectId,
                l.Subject.Name,
                l.TopicId,
                l.Topic != null ? l.Topic.Name : null,
                l.PracticeDate,
                l.CorrectCount,
                l.WrongCount,
                l.BlankCount,
                l.NetScore,
                l.SourceName))
            .ToListAsync(cancellationToken);
    }

    public async Task<MockExamDto> CreateMockExamAsync(
        Guid userId,
        CreateMockExamRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Deneme adı zorunludur.");
        }

        if (request.SubjectResults is null || request.SubjectResults.Count == 0)
        {
            throw new ValidationAppException("En az bir ders sonucu girmelisiniz.");
        }

        await _accessValidator.EnsureSubjectsAccessibleAsync(
            userId,
            request.SubjectResults.Select(x => x.SubjectId),
            cancellationToken);

        var exam = BuildMockExamEntity(userId, request);
        _dbContext.MockExams.Add(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var totalQuestions = exam.TotalCorrect + exam.TotalWrong + exam.TotalBlank;
        await _gamificationService.RecordStudyActivityAsync(userId, request.DurationMinutes, totalQuestions, 50, cancellationToken);

        _logger.LogInformation("Deneme sınavı kaydedildi: {ExamId}, Toplam Net: {TotalNet}", exam.Id, exam.TotalNet);
        return await GetSingleMockExamDtoAsync(exam.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<MockExamDto>> GetMockExamsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.MockExams
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.ExamDate)
            .ThenByDescending(m => m.CreatedAtUtc)
            .Select(m => new MockExamDto(
                m.Id,
                m.ExamType,
                m.ScoreBranch,
                m.Title,
                m.PublisherName,
                m.ExamDate,
                m.DurationMinutes,
                m.TotalCorrect,
                m.TotalWrong,
                m.TotalBlank,
                m.TotalNet,
                m.Notes,
                m.SubjectResults.Select(r => new MockExamSubjectResultDto(
                    r.SubjectId,
                    r.Subject.Name,
                    r.CorrectCount,
                    r.WrongCount,
                    r.BlankCount,
                    r.NetScore)).ToList()))
            .ToListAsync(cancellationToken);
    }

    public async Task DeleteMockExamAsync(Guid userId, Guid mockExamId, CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.MockExams
            .FirstOrDefaultAsync(m => m.Id == mockExamId && m.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Deneme sınavı bulunamadı.");

        _dbContext.MockExams.Remove(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static int ValidateDailyPracticeRequest(LogDailyPracticeRequest request)
    {
        if (request.CorrectCount < 0 || request.WrongCount < 0 || request.BlankCount < 0)
        {
            throw new ValidationAppException("Soru adetleri negatif olamaz.");
        }

        var totalQuestions = request.CorrectCount + request.WrongCount + request.BlankCount;
        if (totalQuestions <= 0)
        {
            throw new ValidationAppException("En az 1 çözülmüş soru girmelisiniz.");
        }

        return totalQuestions;
    }

    private MockExam BuildMockExamEntity(Guid userId, CreateMockExamRequest request)
    {
        var exam = new MockExam
        {
            UserId = userId,
            ExamType = request.ExamType,
            ScoreBranch = request.ScoreBranch,
            Title = request.Title.Trim(),
            PublisherName = request.PublisherName?.Trim(),
            ExamDate = request.ExamDate,
            DurationMinutes = Math.Max(1, request.DurationMinutes),
            Notes = request.Notes?.Trim()
        };

        foreach (var item in request.SubjectResults)
        {
            if (item.BlankCount < 0)
            {
                throw new ValidationAppException("Boş soru sayısı negatif olamaz.");
            }

            var net = _netCalculator.CalculateNet(item.CorrectCount, item.WrongCount);
            exam.TotalCorrect += item.CorrectCount;
            exam.TotalWrong += item.WrongCount;
            exam.TotalBlank += item.BlankCount;
            exam.TotalNet += net;

            exam.SubjectResults.Add(new MockExamSubjectResult
            {
                SubjectId = item.SubjectId,
                CorrectCount = item.CorrectCount,
                WrongCount = item.WrongCount,
                BlankCount = item.BlankCount,
                NetScore = net
            });
        }

        return exam;
    }

    private async Task<DailyPracticeLogDto> GetDailyLogDtoAsync(Guid logId, CancellationToken cancellationToken) =>
        await _dbContext.DailyPracticeLogs
            .AsNoTracking()
            .Where(l => l.Id == logId)
            .Select(l => new DailyPracticeLogDto(
                l.Id,
                l.SubjectId,
                l.Subject.Name,
                l.TopicId,
                l.Topic != null ? l.Topic.Name : null,
                l.PracticeDate,
                l.CorrectCount,
                l.WrongCount,
                l.BlankCount,
                l.NetScore,
                l.SourceName))
            .FirstAsync(cancellationToken);

    private async Task<MockExamDto> GetSingleMockExamDtoAsync(Guid examId, CancellationToken cancellationToken) =>
        await _dbContext.MockExams
            .AsNoTracking()
            .Where(m => m.Id == examId)
            .Select(m => new MockExamDto(
                m.Id,
                m.ExamType,
                m.ScoreBranch,
                m.Title,
                m.PublisherName,
                m.ExamDate,
                m.DurationMinutes,
                m.TotalCorrect,
                m.TotalWrong,
                m.TotalBlank,
                m.TotalNet,
                m.Notes,
                m.SubjectResults.Select(r => new MockExamSubjectResultDto(
                    r.SubjectId,
                    r.Subject.Name,
                    r.CorrectCount,
                    r.WrongCount,
                    r.BlankCount,
                    r.NetScore)).ToList()))
            .FirstAsync(cancellationToken);
}

public sealed class MistakeLogService : IMistakeLogService
{
    private readonly IAppDbContext _dbContext;
    private readonly IEntityAccessValidator _accessValidator;
    private readonly IFileStorageService _fileStorageService;
    private readonly IQuotaChecker _quotaChecker;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<MistakeLogService> _logger;

    public MistakeLogService(
        IAppDbContext dbContext,
        IEntityAccessValidator accessValidator,
        IFileStorageService fileStorageService,
        IQuotaChecker quotaChecker,
        IDateTimeProvider dateTimeProvider,
        ILogger<MistakeLogService> logger)
    {
        _dbContext = dbContext;
        _accessValidator = accessValidator;
        _fileStorageService = fileStorageService;
        _quotaChecker = quotaChecker;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<MistakeEntryDto>> GetMistakesAsync(
        Guid userId,
        Guid? subjectId,
        bool? unresolvedOnly,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.MistakeEntries
            .AsNoTracking()
            .Where(m => m.UserId == userId);

        if (subjectId.HasValue)
        {
            query = query.Where(m => m.SubjectId == subjectId.Value);
        }

        if (unresolvedOnly == true)
        {
            query = query.Where(m => !m.IsResolved);
        }

        return await query
            .OrderBy(m => m.IsResolved)
            .ThenBy(m => m.NextReviewAtUtc)
            .Select(m => new MistakeEntryDto(
                m.Id,
                m.SubjectId,
                m.Subject.Name,
                m.TopicId,
                m.Topic != null ? m.Topic.Name : null,
                m.MockExamId,
                m.ImageFileId,
                m.Title,
                m.AnalysisNote,
                m.SourceName,
                m.ReviewCount,
                m.IsResolved,
                m.NextReviewAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<MistakeEntryDto> CreateMistakeAsync(
        Guid userId,
        CreateMistakeRequest request,
        FileUploadPayload? imageFile,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Hata defteri başlığı zorunludur.");
        }

        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(userId, request.TopicId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureMockExamOwnedAsync(userId, request.MockExamId, cancellationToken);

        Guid? imageFileId = null;
        if (imageFile is not null)
        {
            await _quotaChecker.EnsureCanUploadFileAsync(userId, imageFile.SizeBytes, cancellationToken);
            var stored = await _fileStorageService.SaveAsync(userId, imageFile, cancellationToken);
            imageFileId = stored.FileId;
        }

        var entry = new MistakeEntry
        {
            UserId = userId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            MockExamId = request.MockExamId,
            ImageFileId = imageFileId,
            Title = request.Title.Trim(),
            AnalysisNote = request.AnalysisNote?.Trim(),
            SourceName = request.SourceName?.Trim(),
            NextReviewAtUtc = _dateTimeProvider.UtcNow.AddDays(1)
        };

        _dbContext.MistakeEntries.Add(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Hata defteri kaydı eklendi: {MistakeId}, Kullanıcı: {UserId}", entry.Id, userId);

        return await GetSingleMistakeDtoAsync(entry.Id, cancellationToken);
    }

    public async Task<MistakeEntryDto> MarkReviewedAsync(
        Guid userId,
        Guid mistakeId,
        bool resolved,
        CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.MistakeEntries
            .FirstOrDefaultAsync(m => m.Id == mistakeId && m.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Hata defteri kaydı bulunamadı.");

        var now = _dateTimeProvider.UtcNow;
        entry.ReviewCount += 1;
        entry.IsResolved = resolved;
        entry.NextReviewAtUtc = resolved ? now.AddDays(30) : now.AddDays(Math.Min(14, entry.ReviewCount * 2));
        entry.UpdatedAtUtc = now;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetSingleMistakeDtoAsync(entry.Id, cancellationToken);
    }

    public async Task<(Stream Content, string ContentType, string FileName)> OpenMistakeImageAsync(
        Guid fileId,
        Guid requesterUserId,
        CancellationToken cancellationToken = default)
    {
        var ownerId = await _dbContext.FileAttachments
            .AsNoTracking()
            .Where(f => f.Id == fileId)
            .Select(f => (Guid?)f.OwnerUserId)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Dosya bulunamadı.");

        if (ownerId != requesterUserId)
        {
            var isLinkedCoach = await _dbContext.CoachStudentLinks
                .AsNoTracking()
                .AnyAsync(l => l.CoachId == requesterUserId && l.StudentId == ownerId && l.Status == LinkStatus.Active, cancellationToken);

            if (!isLinkedCoach)
            {
                throw new ForbiddenException("Bu dosyaya erişim yetkiniz yok.");
            }
        }

        return await _fileStorageService.OpenReadAsync(fileId, cancellationToken);
    }

    public async Task DeleteMistakeAsync(Guid userId, Guid mistakeId, CancellationToken cancellationToken = default)
    {
        var entry = await _dbContext.MistakeEntries
            .FirstOrDefaultAsync(m => m.Id == mistakeId && m.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Hata defteri kaydı bulunamadı.");

        var imageFileId = entry.ImageFileId;
        _dbContext.MistakeEntries.Remove(entry);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (imageFileId.HasValue)
        {
            await _fileStorageService.DeleteAsync(imageFileId.Value, userId, cancellationToken);
        }
    }

    private async Task<MistakeEntryDto> GetSingleMistakeDtoAsync(Guid mistakeId, CancellationToken cancellationToken) =>
        await _dbContext.MistakeEntries
            .AsNoTracking()
            .Where(m => m.Id == mistakeId)
            .Select(m => new MistakeEntryDto(
                m.Id,
                m.SubjectId,
                m.Subject.Name,
                m.TopicId,
                m.Topic != null ? m.Topic.Name : null,
                m.MockExamId,
                m.ImageFileId,
                m.Title,
                m.AnalysisNote,
                m.SourceName,
                m.ReviewCount,
                m.IsResolved,
                m.NextReviewAtUtc))
            .FirstAsync(cancellationToken);
}

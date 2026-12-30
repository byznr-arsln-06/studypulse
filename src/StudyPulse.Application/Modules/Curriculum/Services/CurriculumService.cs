using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Curriculum.DTOs;
using StudyPulse.Application.Modules.Curriculum.Interfaces;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Curriculum.Services;

public sealed class CurriculumService : ICurriculumService
{
    private readonly IAppDbContext _dbContext;
    private readonly IGenericRepository<Subject> _subjectRepository;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<CurriculumService> _logger;

    public CurriculumService(
        IAppDbContext dbContext,
        IGenericRepository<Subject> subjectRepository,
        IDateTimeProvider dateTimeProvider,
        ILogger<CurriculumService> logger)
    {
        _dbContext = dbContext;
        _subjectRepository = subjectRepository;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(Guid userId, ExamType? examType, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Subjects
            .AsNoTracking()
            .Include(s => s.Topics.OrderBy(t => t.OrderIndex))
            .Where(s => s.IsSystemTemplate || s.OwnerUserId == userId);

        if (examType.HasValue)
        {
            query = query.Where(s => s.ExamType == examType.Value);
        }

        var subjects = await query
            .OrderBy(s => s.ExamType)
            .ThenBy(s => s.OrderIndex)
            .ToListAsync(cancellationToken);

        var progressMap = await _dbContext.UserTopicProgresses
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .ToDictionaryAsync(p => p.TopicId, cancellationToken);

        return subjects.Select(s => MapSubject(s, progressMap)).ToList();
    }

    public async Task<SubjectDto> CreateCustomSubjectAsync(Guid userId, CreateSubjectRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationAppException("Ders adı zorunludur.");
        }

        var nextOrder = await _dbContext.Subjects
            .AsNoTracking()
            .Where(s => s.OwnerUserId == userId)
            .Select(s => (int?)s.OrderIndex)
            .MaxAsync(cancellationToken) ?? 100;

        var subject = new Subject
        {
            OwnerUserId = userId,
            ExamType = request.ExamType,
            ScoreBranch = request.ScoreBranch,
            Name = request.Name.Trim(),
            ColorHex = string.IsNullOrWhiteSpace(request.ColorHex) ? "#2563EB" : request.ColorHex.Trim(),
            OrderIndex = nextOrder + 1,
            IsSystemTemplate = false
        };

        await _subjectRepository.AddAsync(subject, cancellationToken);
        await _subjectRepository.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Özel ders eklendi: {SubjectId}, Kullanıcı: {UserId}", subject.Id, userId);

        return MapSubject(subject, new Dictionary<Guid, UserTopicProgress>());
    }

    public async Task<TopicProgressItemDto> CreateCustomTopicAsync(Guid userId, CreateTopicRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationAppException("Konu adı zorunludur.");
        }

        var subject = await _dbContext.Subjects
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SubjectId, cancellationToken)
            ?? throw new NotFoundException("Ders bulunamadı.");

        if (!subject.IsSystemTemplate && subject.OwnerUserId != userId)
        {
            throw new ForbiddenException("Bu derse konu ekleme yetkiniz yok.");
        }

        var maxOrder = await _dbContext.Topics
            .AsNoTracking()
            .Where(t => t.SubjectId == request.SubjectId)
            .Select(t => (int?)t.OrderIndex)
            .MaxAsync(cancellationToken) ?? 0;

        var topic = new Topic
        {
            SubjectId = request.SubjectId,
            ParentTopicId = request.ParentTopicId,
            Name = request.Name.Trim(),
            EstimatedMinutes = Math.Clamp(request.EstimatedMinutes, 15, 600),
            DifficultyLevel = Math.Clamp(request.DifficultyLevel, 1, 5),
            OrderIndex = maxOrder + 1
        };

        _dbContext.Topics.Add(topic);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Konu eklendi: {TopicId}, Ders: {SubjectId}", topic.Id, request.SubjectId);

        return MapTopic(topic, null);
    }

    public async Task<TopicProgressItemDto> UpdateTopicProgressAsync(
        Guid userId,
        Guid topicId,
        UpdateTopicProgressRequest request,
        CancellationToken cancellationToken = default)
    {
        var topic = await _dbContext.Topics
            .AsNoTracking()
            .Include(t => t.Subject)
            .FirstOrDefaultAsync(t => t.Id == topicId, cancellationToken)
            ?? throw new NotFoundException("Konu bulunamadı.");

        if (!topic.Subject.IsSystemTemplate && topic.Subject.OwnerUserId != userId)
        {
            throw new ForbiddenException("Bu konuya erişim yetkiniz yok.");
        }

        var progress = await _dbContext.UserTopicProgresses
            .FirstOrDefaultAsync(p => p.UserId == userId && p.TopicId == topicId, cancellationToken);

        var now = _dateTimeProvider.UtcNow;
        if (progress is null)
        {
            progress = new UserTopicProgress
            {
                UserId = userId,
                TopicId = topicId
            };
            _dbContext.UserTopicProgresses.Add(progress);
        }

        progress.Status = request.Status;
        progress.ConfidenceScore = Math.Clamp(request.ConfidenceScore, 1, 5);
        progress.PersonalSummary = request.PersonalSummary?.Trim();
        progress.LastStudiedAtUtc = now;
        progress.UpdatedAtUtc = now;

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Konu ilerlemesi güncellendi: {UserId}, Konu: {TopicId}, Durum: {Status}", userId, topicId, progress.Status);

        return MapTopic(topic, progress);
    }

    public async Task DeleteCustomSubjectAsync(Guid userId, Guid subjectId, CancellationToken cancellationToken = default)
    {
        var subject = await _subjectRepository.GetByIdAsync(subjectId, asNoTracking: false, cancellationToken)
            ?? throw new NotFoundException("Ders bulunamadı.");

        if (subject.IsSystemTemplate || subject.OwnerUserId != userId)
        {
            throw new ForbiddenException("Sistem şablonları veya başkasına ait dersler silinemez.");
        }

        _subjectRepository.Remove(subject);
        await _subjectRepository.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Özel ders silindi: {SubjectId}, Kullanıcı: {UserId}", subjectId, userId);
    }

    private static SubjectDto MapSubject(Subject subject, Dictionary<Guid, UserTopicProgress> progressMap) =>
        new(
            subject.Id,
            subject.ExamType,
            subject.ScoreBranch,
            subject.Name,
            subject.ColorHex,
            subject.OrderIndex,
            subject.IsSystemTemplate,
            subject.Topics
                .OrderBy(t => t.OrderIndex)
                .Select(t => MapTopic(t, progressMap.GetValueOrDefault(t.Id)))
                .ToList());

    private static TopicProgressItemDto MapTopic(Topic topic, UserTopicProgress? progress) =>
        new(
            topic.Id,
            topic.SubjectId,
            topic.ParentTopicId,
            topic.Name,
            topic.OrderIndex,
            topic.EstimatedMinutes,
            topic.DifficultyLevel,
            progress?.Status ?? TopicStatus.NotStarted,
            progress?.ConfidenceScore ?? 1,
            progress?.PersonalSummary,
            progress?.LastStudiedAtUtc);
}

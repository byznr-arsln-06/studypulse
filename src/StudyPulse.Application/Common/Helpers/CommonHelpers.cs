using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;

namespace StudyPulse.Application.Common.Helpers;

public static class CodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string GenerateCode(int length = 6, string prefix = "")
    {
        Span<char> buffer = stackalloc char[length];
        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return string.IsNullOrEmpty(prefix) ? new string(buffer) : $"{prefix}{new string(buffer)}";
    }
}

public interface IEntityAccessValidator
{
    Task EnsureSubjectAccessibleAsync(Guid userId, Guid? subjectId, CancellationToken cancellationToken = default);
    Task EnsureSubjectsAccessibleAsync(Guid userId, IEnumerable<Guid> subjectIds, CancellationToken cancellationToken = default);
    Task EnsureTopicAccessibleAsync(Guid userId, Guid? topicId, Guid? expectedSubjectId = null, CancellationToken cancellationToken = default);
    Task EnsureMockExamOwnedAsync(Guid userId, Guid? mockExamId, CancellationToken cancellationToken = default);
    Task EnsureActiveRoomParticipantAsync(Guid userId, Guid? studyRoomId, CancellationToken cancellationToken = default);
}

public sealed class EntityAccessValidator : IEntityAccessValidator
{
    private readonly IAppDbContext _dbContext;

    public EntityAccessValidator(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task EnsureSubjectAccessibleAsync(Guid userId, Guid? subjectId, CancellationToken cancellationToken = default)
    {
        if (!subjectId.HasValue)
        {
            return;
        }

        var subject = await _dbContext.Subjects
            .AsNoTracking()
            .Select(s => new { s.Id, s.IsSystemTemplate, s.OwnerUserId })
            .FirstOrDefaultAsync(s => s.Id == subjectId.Value, cancellationToken)
            ?? throw new NotFoundException("Belirtilen ders bulunamadı.");

        if (!subject.IsSystemTemplate && subject.OwnerUserId != userId)
        {
            throw new ForbiddenException("Bu derse erişim yetkiniz yok.");
        }
    }

    public async Task EnsureSubjectsAccessibleAsync(
        Guid userId,
        IEnumerable<Guid> subjectIds,
        CancellationToken cancellationToken = default)
    {
        var distinctIds = subjectIds.Distinct().ToList();
        if (distinctIds.Count == 0)
        {
            return;
        }

        var subjects = await _dbContext.Subjects
            .AsNoTracking()
            .Where(s => distinctIds.Contains(s.Id))
            .Select(s => new { s.Id, s.IsSystemTemplate, s.OwnerUserId })
            .ToListAsync(cancellationToken);

        if (subjects.Count != distinctIds.Count)
        {
            throw new NotFoundException("Belirtilen derslerden biri bulunamadı.");
        }

        if (subjects.Any(s => !s.IsSystemTemplate && s.OwnerUserId != userId))
        {
            throw new ForbiddenException("Bu derslerden birine erişim yetkiniz yok.");
        }
    }

    public async Task EnsureTopicAccessibleAsync(
        Guid userId,
        Guid? topicId,
        Guid? expectedSubjectId = null,
        CancellationToken cancellationToken = default)
    {
        if (!topicId.HasValue)
        {
            return;
        }

        var topic = await _dbContext.Topics
            .AsNoTracking()
            .Select(t => new { t.Id, t.SubjectId, t.Subject.IsSystemTemplate, t.Subject.OwnerUserId })
            .FirstOrDefaultAsync(t => t.Id == topicId.Value, cancellationToken)
            ?? throw new NotFoundException("Belirtilen konu bulunamadı.");

        if (!topic.IsSystemTemplate && topic.OwnerUserId != userId)
        {
            throw new ForbiddenException("Bu konuya erişim yetkiniz yok.");
        }

        if (expectedSubjectId.HasValue && topic.SubjectId != expectedSubjectId.Value)
        {
            throw new ValidationAppException("Seçilen konu belirtilen derse ait değil.");
        }
    }

    public async Task EnsureMockExamOwnedAsync(Guid userId, Guid? mockExamId, CancellationToken cancellationToken = default)
    {
        if (!mockExamId.HasValue)
        {
            return;
        }

        var owns = await _dbContext.MockExams
            .AsNoTracking()
            .AnyAsync(m => m.Id == mockExamId.Value && m.UserId == userId, cancellationToken);

        if (!owns)
        {
            throw new NotFoundException("Belirtilen deneme sınavı bulunamadı.");
        }
    }

    public async Task EnsureActiveRoomParticipantAsync(Guid userId, Guid? studyRoomId, CancellationToken cancellationToken = default)
    {
        if (!studyRoomId.HasValue)
        {
            return;
        }

        var isParticipant = await _dbContext.StudyRoomParticipants
            .AsNoTracking()
            .AnyAsync(p => p.StudyRoomId == studyRoomId.Value && p.UserId == userId && p.LeftAtUtc == null, cancellationToken);

        if (!isParticipant)
        {
            throw new ForbiddenException("Bu çalışma odasında aktif katılımınız bulunmuyor.");
        }
    }
}

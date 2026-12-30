using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Notes.DTOs;
using StudyPulse.Application.Modules.Notes.Interfaces;
using StudyPulse.Domain.Entities.Notes;

namespace StudyPulse.Application.Modules.Notes.Services;

public sealed class NoteService : INoteService
{
    private readonly IAppDbContext _dbContext;
    private readonly IEntityAccessValidator _accessValidator;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<NoteService> _logger;

    public NoteService(
        IAppDbContext dbContext,
        IEntityAccessValidator accessValidator,
        IDateTimeProvider dateTimeProvider,
        ILogger<NoteService> logger)
    {
        _dbContext = dbContext;
        _accessValidator = accessValidator;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StudyNoteDto>> GetNotesAsync(
        Guid userId,
        Guid? subjectId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StudyNotes
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (subjectId.HasValue)
        {
            query = query.Where(n => n.SubjectId == subjectId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(n => n.Title.Contains(term) || n.MarkdownContent.Contains(term) || (n.TagsCsv != null && n.TagsCsv.Contains(term)));
        }

        var rows = await query
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.UpdatedAtUtc ?? n.CreatedAtUtc)
            .Select(n => new
            {
                n.Id,
                n.SubjectId,
                SubjectName = n.Subject != null ? n.Subject.Name : null,
                n.TopicId,
                TopicName = n.Topic != null ? n.Topic.Name : null,
                n.Title,
                n.MarkdownContent,
                n.TagsCsv,
                n.IsPinned,
                UpdatedAt = n.UpdatedAtUtc ?? n.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new StudyNoteDto(
            r.Id,
            r.SubjectId,
            r.SubjectName,
            r.TopicId,
            r.TopicName,
            r.Title,
            r.MarkdownContent,
            SplitTags(r.TagsCsv),
            r.IsPinned,
            r.UpdatedAt)).ToList();
    }

    public async Task<StudyNoteDto> CreateNoteAsync(Guid userId, UpsertNoteRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Not başlığı zorunludur.");
        }

        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(userId, request.TopicId, request.SubjectId, cancellationToken);

        var note = new StudyNote
        {
            UserId = userId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            Title = request.Title.Trim(),
            MarkdownContent = request.MarkdownContent ?? string.Empty,
            TagsCsv = JoinTags(request.Tags),
            IsPinned = request.IsPinned
        };

        _dbContext.StudyNotes.Add(note);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Ders notu oluşturuldu: {NoteId}, Kullanıcı: {UserId}", note.Id, userId);

        return await GetNoteDtoAsync(note.Id, cancellationToken);
    }

    public async Task<StudyNoteDto> UpdateNoteAsync(Guid userId, Guid noteId, UpsertNoteRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Not başlığı zorunludur.");
        }

        var note = await _dbContext.StudyNotes
            .FirstOrDefaultAsync(n => n.Id == noteId && n.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Not bulunamadı.");

        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(userId, request.TopicId, request.SubjectId, cancellationToken);

        note.SubjectId = request.SubjectId;
        note.TopicId = request.TopicId;
        note.Title = request.Title.Trim();
        note.MarkdownContent = request.MarkdownContent ?? string.Empty;
        note.TagsCsv = JoinTags(request.Tags);
        note.IsPinned = request.IsPinned;
        note.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetNoteDtoAsync(note.Id, cancellationToken);
    }

    public async Task DeleteNoteAsync(Guid userId, Guid noteId, CancellationToken cancellationToken = default)
    {
        var note = await _dbContext.StudyNotes
            .FirstOrDefaultAsync(n => n.Id == noteId && n.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Not bulunamadı.");

        _dbContext.StudyNotes.Remove(note);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<StudyNoteDto> GetNoteDtoAsync(Guid noteId, CancellationToken cancellationToken)
    {
        var row = await _dbContext.StudyNotes
            .AsNoTracking()
            .Where(n => n.Id == noteId)
            .Select(n => new
            {
                n.Id,
                n.SubjectId,
                SubjectName = n.Subject != null ? n.Subject.Name : null,
                n.TopicId,
                TopicName = n.Topic != null ? n.Topic.Name : null,
                n.Title,
                n.MarkdownContent,
                n.TagsCsv,
                n.IsPinned,
                UpdatedAt = n.UpdatedAtUtc ?? n.CreatedAtUtc
            })
            .FirstAsync(cancellationToken);

        return new StudyNoteDto(
            row.Id,
            row.SubjectId,
            row.SubjectName,
            row.TopicId,
            row.TopicName,
            row.Title,
            row.MarkdownContent,
            SplitTags(row.TagsCsv),
            row.IsPinned,
            row.UpdatedAt);
    }

    private static string? JoinTags(IReadOnlyList<string>? tags) =>
        tags is null || tags.Count == 0
            ? null
            : string.Join(",", tags.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct());

    private static IReadOnlyList<string> SplitTags(string? csv) =>
        string.IsNullOrWhiteSpace(csv)
            ? []
            : csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

public sealed class ResourceService : IResourceService
{
    private readonly IAppDbContext _dbContext;
    private readonly IEntityAccessValidator _accessValidator;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<ResourceService> _logger;

    public ResourceService(
        IAppDbContext dbContext,
        IEntityAccessValidator accessValidator,
        IDateTimeProvider dateTimeProvider,
        ILogger<ResourceService> logger)
    {
        _dbContext = dbContext;
        _accessValidator = accessValidator;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StudyResourceDto>> GetResourcesAsync(Guid userId, Guid? subjectId, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StudyResources
            .AsNoTracking()
            .Where(r => r.UserId == userId);

        if (subjectId.HasValue)
        {
            query = query.Where(r => r.SubjectId == subjectId.Value);
        }

        return await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new StudyResourceDto(
                r.Id,
                r.SubjectId,
                r.Subject != null ? r.Subject.Name : null,
                r.Title,
                r.Type,
                r.UrlOrLocation,
                r.TotalUnits,
                r.CompletedUnits,
                r.TotalUnits > 0 ? Math.Round((decimal)r.CompletedUnits * 100m / r.TotalUnits, 1) : 0m))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudyResourceDto> CreateResourceAsync(Guid userId, UpsertResourceRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Kaynak adı zorunludur.");
        }

        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);

        var totalUnits = Math.Max(1, request.TotalUnits);
        var completed = Math.Clamp(request.CompletedUnits, 0, totalUnits);

        var resource = new StudyResource
        {
            UserId = userId,
            SubjectId = request.SubjectId,
            Title = request.Title.Trim(),
            Type = request.Type,
            UrlOrLocation = request.UrlOrLocation?.Trim(),
            TotalUnits = totalUnits,
            CompletedUnits = completed
        };

        _dbContext.StudyResources.Add(resource);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Çalışma kaynağı eklendi: {ResourceId}, Kullanıcı: {UserId}", resource.Id, userId);

        return await GetResourceDtoAsync(resource.Id, cancellationToken);
    }

    public async Task<StudyResourceDto> UpdateProgressAsync(Guid userId, Guid resourceId, int completedUnits, CancellationToken cancellationToken = default)
    {
        var resource = await _dbContext.StudyResources
            .FirstOrDefaultAsync(r => r.Id == resourceId && r.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Kaynak bulunamadı.");

        resource.CompletedUnits = Math.Clamp(completedUnits, 0, resource.TotalUnits);
        resource.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetResourceDtoAsync(resource.Id, cancellationToken);
    }

    public async Task DeleteResourceAsync(Guid userId, Guid resourceId, CancellationToken cancellationToken = default)
    {
        var resource = await _dbContext.StudyResources
            .FirstOrDefaultAsync(r => r.Id == resourceId && r.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Kaynak bulunamadı.");

        _dbContext.StudyResources.Remove(resource);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<StudyResourceDto> GetResourceDtoAsync(Guid resourceId, CancellationToken cancellationToken)
    {
        return await _dbContext.StudyResources
            .AsNoTracking()
            .Where(r => r.Id == resourceId)
            .Select(r => new StudyResourceDto(
                r.Id,
                r.SubjectId,
                r.Subject != null ? r.Subject.Name : null,
                r.Title,
                r.Type,
                r.UrlOrLocation,
                r.TotalUnits,
                r.CompletedUnits,
                r.TotalUnits > 0 ? Math.Round((decimal)r.CompletedUnits * 100m / r.TotalUnits, 1) : 0m))
            .FirstAsync(cancellationToken);
    }
}

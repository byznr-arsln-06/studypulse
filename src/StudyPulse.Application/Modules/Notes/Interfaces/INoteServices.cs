using StudyPulse.Application.Modules.Notes.DTOs;

namespace StudyPulse.Application.Modules.Notes.Interfaces;

public interface INoteService
{
    Task<IReadOnlyList<StudyNoteDto>> GetNotesAsync(Guid userId, Guid? subjectId, string? search, CancellationToken cancellationToken = default);
    Task<StudyNoteDto> CreateNoteAsync(Guid userId, UpsertNoteRequest request, CancellationToken cancellationToken = default);
    Task<StudyNoteDto> UpdateNoteAsync(Guid userId, Guid noteId, UpsertNoteRequest request, CancellationToken cancellationToken = default);
    Task DeleteNoteAsync(Guid userId, Guid noteId, CancellationToken cancellationToken = default);
}

public interface IResourceService
{
    Task<IReadOnlyList<StudyResourceDto>> GetResourcesAsync(Guid userId, Guid? subjectId, CancellationToken cancellationToken = default);
    Task<StudyResourceDto> CreateResourceAsync(Guid userId, UpsertResourceRequest request, CancellationToken cancellationToken = default);
    Task<StudyResourceDto> UpdateProgressAsync(Guid userId, Guid resourceId, int completedUnits, CancellationToken cancellationToken = default);
    Task DeleteResourceAsync(Guid userId, Guid resourceId, CancellationToken cancellationToken = default);
}

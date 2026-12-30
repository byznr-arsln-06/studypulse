using StudyPulse.Application.Modules.Planner.DTOs;

namespace StudyPulse.Application.Modules.Planner.Interfaces;

public interface IPlannerService
{
    Task<IReadOnlyList<StudyPlanItemDto>> GetPlanRangeAsync(Guid userId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
    Task<StudyPlanItemDto> CreatePlanItemAsync(Guid userId, CreatePlanItemRequest request, CancellationToken cancellationToken = default);
    Task<StudyPlanItemDto> ToggleCompleteAsync(Guid userId, Guid planItemId, CancellationToken cancellationToken = default);
    Task<int> RescheduleUnfinishedAsync(Guid userId, RescheduleUnfinishedRequest request, CancellationToken cancellationToken = default);
    Task DeletePlanItemAsync(Guid userId, Guid planItemId, CancellationToken cancellationToken = default);
}

public interface IStudySessionService
{
    Task<StudySessionDto> StartSessionAsync(Guid userId, StartSessionRequest request, CancellationToken cancellationToken = default);
    Task<StudySessionDto> CompleteSessionAsync(Guid userId, Guid sessionId, CompleteSessionRequest request, CancellationToken cancellationToken = default);
    Task<StudySessionDto> LogManualSessionAsync(Guid userId, LogManualSessionRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudySessionDto>> GetRecentSessionsAsync(Guid userId, int days = 14, CancellationToken cancellationToken = default);
}

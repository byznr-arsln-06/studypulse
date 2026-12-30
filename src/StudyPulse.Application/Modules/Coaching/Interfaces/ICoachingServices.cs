using StudyPulse.Application.Modules.Coaching.DTOs;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Coaching.Interfaces;

public interface ICoachingService
{
    Task<LinkedStudentSummaryDto> RequestStudentLinkAsync(Guid coachId, LinkStudentRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LinkedStudentSummaryDto>> GetMyStudentsAsync(Guid coachId, CancellationToken cancellationToken = default);
    Task<AssignedTaskDto> AssignTaskAsync(Guid coachId, CreateAssignedTaskRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssignedTaskDto>> GetTasksForCoachAsync(Guid coachId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssignedTaskDto>> GetMyAssignedTasksAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<AssignedTaskDto> UpdateTaskStatusAsync(Guid studentId, Guid taskId, AssignmentStatus status, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PendingLinkRequestDto>> GetPendingRequestsForStudentAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task RespondToCoachLinkAsync(Guid studentId, Guid linkId, bool accept, CancellationToken cancellationToken = default);
}

public interface IParentPortalService
{
    Task<LinkedStudentSummaryDto> RequestStudentLinkAsync(Guid parentId, LinkStudentRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ParentStudentOverviewDto>> GetLinkedChildrenOverviewAsync(Guid parentId, CancellationToken cancellationToken = default);
    Task RespondToParentLinkAsync(Guid studentId, Guid linkId, bool accept, CancellationToken cancellationToken = default);
}

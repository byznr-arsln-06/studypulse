using StudyPulse.Application.Modules.Admin.DTOs;

namespace StudyPulse.Application.Modules.Admin.Interfaces;

public interface IAdminService
{
    Task<AdminSystemOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(CancellationToken cancellationToken = default);
    Task ToggleUserActiveAsync(Guid adminUserId, Guid targetUserId, CancellationToken cancellationToken = default);
    Task<Guid> CreateTemplateSubjectAsync(CreateTemplateSubjectRequest request, CancellationToken cancellationToken = default);
    Task<Guid> CreateTemplateTopicAsync(CreateTemplateTopicRequest request, CancellationToken cancellationToken = default);
}

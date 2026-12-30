using StudyPulse.Application.Modules.Analytics.DTOs;

namespace StudyPulse.Application.Modules.Analytics.Interfaces;

public interface IAnalyticsService
{
    Task<StudentDashboardAnalyticsDto> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<byte[]> ExportStudySummaryCsvAsync(Guid userId, int days = 30, CancellationToken cancellationToken = default);
}

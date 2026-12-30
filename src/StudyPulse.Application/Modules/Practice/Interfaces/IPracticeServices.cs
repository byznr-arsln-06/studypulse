using StudyPulse.Application.Common.Models;
using StudyPulse.Application.Modules.Practice.DTOs;

namespace StudyPulse.Application.Modules.Practice.Interfaces;

public interface INetCalculator
{
    decimal CalculateNet(int correct, int wrong);
}

public interface IPracticeService
{
    Task<DailyPracticeLogDto> LogDailyPracticeAsync(Guid userId, LogDailyPracticeRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DailyPracticeLogDto>> GetDailyLogsAsync(Guid userId, int days = 30, CancellationToken cancellationToken = default);
    Task<MockExamDto> CreateMockExamAsync(Guid userId, CreateMockExamRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MockExamDto>> GetMockExamsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeleteMockExamAsync(Guid userId, Guid mockExamId, CancellationToken cancellationToken = default);
}

public interface IMistakeLogService
{
    Task<IReadOnlyList<MistakeEntryDto>> GetMistakesAsync(Guid userId, Guid? subjectId, bool? unresolvedOnly, CancellationToken cancellationToken = default);
    Task<MistakeEntryDto> CreateMistakeAsync(Guid userId, CreateMistakeRequest request, FileUploadPayload? imageFile, CancellationToken cancellationToken = default);
    Task<MistakeEntryDto> MarkReviewedAsync(Guid userId, Guid mistakeId, bool resolved, CancellationToken cancellationToken = default);
    Task<(Stream Content, string ContentType, string FileName)> OpenMistakeImageAsync(Guid fileId, Guid requesterUserId, CancellationToken cancellationToken = default);
    Task DeleteMistakeAsync(Guid userId, Guid mistakeId, CancellationToken cancellationToken = default);
}

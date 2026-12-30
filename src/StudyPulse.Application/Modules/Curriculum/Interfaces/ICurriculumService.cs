using StudyPulse.Application.Modules.Curriculum.DTOs;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Curriculum.Interfaces;

public interface ICurriculumService
{
    Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(Guid userId, ExamType? examType, CancellationToken cancellationToken = default);
    Task<SubjectDto> CreateCustomSubjectAsync(Guid userId, CreateSubjectRequest request, CancellationToken cancellationToken = default);
    Task<TopicProgressItemDto> CreateCustomTopicAsync(Guid userId, CreateTopicRequest request, CancellationToken cancellationToken = default);
    Task<TopicProgressItemDto> UpdateTopicProgressAsync(Guid userId, Guid topicId, UpdateTopicProgressRequest request, CancellationToken cancellationToken = default);
    Task DeleteCustomSubjectAsync(Guid userId, Guid subjectId, CancellationToken cancellationToken = default);
}

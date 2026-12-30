using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Curriculum.DTOs;
using StudyPulse.Application.Modules.Curriculum.Interfaces;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class CurriculumController : ControllerBase
{
    private readonly ICurriculumService _curriculumService;
    private readonly ICurrentUserService _currentUser;

    public CurriculumController(ICurriculumService curriculumService, ICurrentUserService currentUser)
    {
        _curriculumService = curriculumService;
        _currentUser = currentUser;
    }

    [HttpGet("subjects")]
    public async Task<ActionResult<IReadOnlyList<SubjectDto>>> GetSubjectsAsync(
        [FromQuery] ExamType? examType,
        CancellationToken cancellationToken) =>
        Ok(await _curriculumService.GetSubjectsAsync(_currentUser.GetRequiredUserId(), examType, cancellationToken));

    [HttpPost("subjects")]
    public async Task<ActionResult<SubjectDto>> CreateSubjectAsync(
        [FromBody] CreateSubjectRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _curriculumService.CreateCustomSubjectAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPost("topics")]
    public async Task<ActionResult<TopicProgressItemDto>> CreateTopicAsync(
        [FromBody] CreateTopicRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _curriculumService.CreateCustomTopicAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPut("topics/{topicId:guid}/progress")]
    public async Task<ActionResult<TopicProgressItemDto>> UpdateProgressAsync(
        Guid topicId,
        [FromBody] UpdateTopicProgressRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _curriculumService.UpdateTopicProgressAsync(_currentUser.GetRequiredUserId(), topicId, request, cancellationToken));

    [HttpDelete("subjects/{subjectId:guid}")]
    public async Task<IActionResult> DeleteSubjectAsync(Guid subjectId, CancellationToken cancellationToken)
    {
        await _curriculumService.DeleteCustomSubjectAsync(_currentUser.GetRequiredUserId(), subjectId, cancellationToken);
        return NoContent();
    }
}

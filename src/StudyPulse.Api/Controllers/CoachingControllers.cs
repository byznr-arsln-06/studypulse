using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Coaching.DTOs;
using StudyPulse.Application.Modules.Coaching.Interfaces;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class CoachingController : ControllerBase
{
    private readonly ICoachingService _coachingService;
    private readonly IParentPortalService _parentPortalService;
    private readonly ICurrentUserService _currentUser;

    public CoachingController(
        ICoachingService coachingService,
        IParentPortalService parentPortalService,
        ICurrentUserService currentUser)
    {
        _coachingService = coachingService;
        _parentPortalService = parentPortalService;
        _currentUser = currentUser;
    }

    [HttpPost("students/link")]
    [Authorize(Roles = nameof(UserRole.Coach))]
    public async Task<ActionResult<LinkedStudentSummaryDto>> LinkStudentAsync(
        [FromBody] LinkStudentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _coachingService.RequestStudentLinkAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpGet("students")]
    [Authorize(Roles = nameof(UserRole.Coach))]
    public async Task<ActionResult<IReadOnlyList<LinkedStudentSummaryDto>>> GetMyStudentsAsync(CancellationToken cancellationToken) =>
        Ok(await _coachingService.GetMyStudentsAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPost("assignments")]
    [Authorize(Roles = nameof(UserRole.Coach))]
    public async Task<ActionResult<AssignedTaskDto>> AssignTaskAsync(
        [FromBody] CreateAssignedTaskRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _coachingService.AssignTaskAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpGet("assignments")]
    [Authorize(Roles = nameof(UserRole.Coach))]
    public async Task<ActionResult<IReadOnlyList<AssignedTaskDto>>> GetCoachTasksAsync(
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken) =>
        Ok(await _coachingService.GetTasksForCoachAsync(_currentUser.GetRequiredUserId(), studentId, cancellationToken));

    [HttpGet("my-assignments")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<ActionResult<IReadOnlyList<AssignedTaskDto>>> GetMyAssignedTasksAsync(CancellationToken cancellationToken) =>
        Ok(await _coachingService.GetMyAssignedTasksAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPatch("my-assignments/{taskId:guid}/status")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<ActionResult<AssignedTaskDto>> UpdateTaskStatusAsync(
        Guid taskId,
        [FromBody] UpdateAssignmentStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _coachingService.UpdateTaskStatusAsync(_currentUser.GetRequiredUserId(), taskId, request.Status, cancellationToken));

    [HttpGet("pending-links")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<ActionResult<IReadOnlyList<PendingLinkRequestDto>>> GetPendingRequestsAsync(CancellationToken cancellationToken) =>
        Ok(await _coachingService.GetPendingRequestsForStudentAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPost("pending-links/coach/{linkId:guid}/respond")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<IActionResult> RespondToCoachAsync(Guid linkId, [FromQuery] bool accept, CancellationToken cancellationToken)
    {
        await _coachingService.RespondToCoachLinkAsync(_currentUser.GetRequiredUserId(), linkId, accept, cancellationToken);
        return NoContent();
    }

    [HttpPost("pending-links/parent/{linkId:guid}/respond")]
    [Authorize(Roles = nameof(UserRole.Student))]
    public async Task<IActionResult> RespondToParentAsync(Guid linkId, [FromQuery] bool accept, CancellationToken cancellationToken)
    {
        await _parentPortalService.RespondToParentLinkAsync(_currentUser.GetRequiredUserId(), linkId, accept, cancellationToken);
        return NoContent();
    }

    public sealed record UpdateAssignmentStatusRequest(AssignmentStatus Status);
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(UserRole.Parent))]
public sealed class ParentController : ControllerBase
{
    private readonly IParentPortalService _parentPortalService;
    private readonly ICurrentUserService _currentUser;

    public ParentController(IParentPortalService parentPortalService, ICurrentUserService currentUser)
    {
        _parentPortalService = parentPortalService;
        _currentUser = currentUser;
    }

    [HttpPost("children/link")]
    public async Task<ActionResult<LinkedStudentSummaryDto>> RequestLinkAsync(
        [FromBody] LinkStudentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _parentPortalService.RequestStudentLinkAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpGet("children/overview")]
    public async Task<ActionResult<IReadOnlyList<ParentStudentOverviewDto>>> GetOverviewAsync(CancellationToken cancellationToken) =>
        Ok(await _parentPortalService.GetLinkedChildrenOverviewAsync(_currentUser.GetRequiredUserId(), cancellationToken));
}

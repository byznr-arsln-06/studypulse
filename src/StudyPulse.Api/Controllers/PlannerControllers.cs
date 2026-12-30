using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Planner.DTOs;
using StudyPulse.Application.Modules.Planner.Interfaces;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PlannerController : ControllerBase
{
    private readonly IPlannerService _plannerService;
    private readonly ICurrentUserService _currentUser;

    public PlannerController(IPlannerService plannerService, ICurrentUserService currentUser)
    {
        _plannerService = plannerService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudyPlanItemDto>>> GetRangeAsync(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        CancellationToken cancellationToken) =>
        Ok(await _plannerService.GetPlanRangeAsync(_currentUser.GetRequiredUserId(), startDate, endDate, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<StudyPlanItemDto>> CreateAsync(
        [FromBody] CreatePlanItemRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _plannerService.CreatePlanItemAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPatch("{planItemId:guid}/toggle")]
    public async Task<ActionResult<StudyPlanItemDto>> ToggleAsync(Guid planItemId, CancellationToken cancellationToken) =>
        Ok(await _plannerService.ToggleCompleteAsync(_currentUser.GetRequiredUserId(), planItemId, cancellationToken));

    [HttpPost("reschedule")]
    public async Task<ActionResult<RescheduleResultResponse>> RescheduleAsync(
        [FromBody] RescheduleUnfinishedRequest request,
        CancellationToken cancellationToken)
    {
        var movedCount = await _plannerService.RescheduleUnfinishedAsync(_currentUser.GetRequiredUserId(), request, cancellationToken);
        return Ok(new RescheduleResultResponse(movedCount));
    }

    public sealed record RescheduleResultResponse(int MovedCount);

    [HttpDelete("{planItemId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid planItemId, CancellationToken cancellationToken)
    {
        await _plannerService.DeletePlanItemAsync(_currentUser.GetRequiredUserId(), planItemId, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class SessionsController : ControllerBase
{
    private readonly IStudySessionService _sessionService;
    private readonly ICurrentUserService _currentUser;

    public SessionsController(IStudySessionService sessionService, ICurrentUserService currentUser)
    {
        _sessionService = sessionService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudySessionDto>>> GetRecentAsync(
        [FromQuery] int days = 14,
        CancellationToken cancellationToken = default) =>
        Ok(await _sessionService.GetRecentSessionsAsync(_currentUser.GetRequiredUserId(), days, cancellationToken));

    [HttpPost("start")]
    public async Task<ActionResult<StudySessionDto>> StartAsync(
        [FromBody] StartSessionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _sessionService.StartSessionAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPost("{sessionId:guid}/complete")]
    public async Task<ActionResult<StudySessionDto>> CompleteAsync(
        Guid sessionId,
        [FromBody] CompleteSessionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _sessionService.CompleteSessionAsync(_currentUser.GetRequiredUserId(), sessionId, request, cancellationToken));

    [HttpPost("manual")]
    public async Task<ActionResult<StudySessionDto>> LogManualAsync(
        [FromBody] LogManualSessionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _sessionService.LogManualSessionAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));
}

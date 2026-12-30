using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Admin.DTOs;
using StudyPulse.Application.Modules.Admin.Interfaces;
using StudyPulse.Application.Modules.AiAssistant.DTOs;
using StudyPulse.Application.Modules.AiAssistant.Interfaces;
using StudyPulse.Application.Modules.Billing.DTOs;
using StudyPulse.Application.Modules.Billing.Interfaces;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class AiController : ControllerBase
{
    private readonly IAiService _aiService;
    private readonly ICurrentUserService _currentUser;

    public AiController(IAiService aiService, ICurrentUserService currentUser)
    {
        _aiService = aiService;
        _currentUser = currentUser;
    }

    [HttpPost("summarize-note")]
    public async Task<ActionResult<AiSummaryResponse>> SummarizeNoteAsync(
        [FromBody] SummarizeNoteRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _aiService.SummarizeAndGenerateCardsAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPost("suggest-plan")]
    public async Task<ActionResult<AiStudyPlanSuggestionResponse>> SuggestPlanAsync(
        [FromBody] StudyPlanSuggestionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _aiService.SuggestWeeklyPlanAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class BillingController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly ICurrentUserService _currentUser;

    public BillingController(ISubscriptionService subscriptionService, ICurrentUserService currentUser)
    {
        _subscriptionService = subscriptionService;
        _currentUser = currentUser;
    }

    [HttpGet("plans")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<SubscriptionPlanDto>>> GetPlansAsync(CancellationToken cancellationToken) =>
        Ok(await _subscriptionService.GetPlansAsync(cancellationToken));

    [HttpGet("me")]
    public async Task<ActionResult<CurrentSubscriptionDto>> GetCurrentAsync(CancellationToken cancellationToken) =>
        Ok(await _subscriptionService.GetCurrentSubscriptionAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPost("upgrade")]
    public async Task<ActionResult<CurrentSubscriptionDto>> UpgradeAsync(
        [FromBody] UpgradeSubscriptionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _subscriptionService.UpgradePlanAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPost("cancel")]
    public async Task<ActionResult<CurrentSubscriptionDto>> CancelAsync(CancellationToken cancellationToken) =>
        Ok(await _subscriptionService.CancelToFreeAsync(_currentUser.GetRequiredUserId(), cancellationToken));
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly ICurrentUserService _currentUser;

    public AdminController(IAdminService adminService, ICurrentUserService currentUser)
    {
        _adminService = adminService;
        _currentUser = currentUser;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<AdminSystemOverviewDto>> GetOverviewAsync(CancellationToken cancellationToken) =>
        Ok(await _adminService.GetOverviewAsync(cancellationToken));

    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<AdminUserDto>>> GetUsersAsync(CancellationToken cancellationToken) =>
        Ok(await _adminService.GetUsersAsync(cancellationToken));

    [HttpPatch("users/{targetUserId:guid}/toggle-active")]
    public async Task<IActionResult> ToggleUserAsync(Guid targetUserId, CancellationToken cancellationToken)
    {
        await _adminService.ToggleUserActiveAsync(_currentUser.GetRequiredUserId(), targetUserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("curriculum/subjects")]
    public async Task<ActionResult<CreatedIdResponse>> CreateTemplateSubjectAsync(
        [FromBody] CreateTemplateSubjectRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _adminService.CreateTemplateSubjectAsync(request, cancellationToken);
        return Ok(new CreatedIdResponse(id));
    }

    [HttpPost("curriculum/topics")]
    public async Task<ActionResult<CreatedIdResponse>> CreateTemplateTopicAsync(
        [FromBody] CreateTemplateTopicRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _adminService.CreateTemplateTopicAsync(request, cancellationToken);
        return Ok(new CreatedIdResponse(id));
    }

    public sealed record CreatedIdResponse(Guid Id);
}

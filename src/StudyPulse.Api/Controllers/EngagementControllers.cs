using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Analytics.DTOs;
using StudyPulse.Application.Modules.Analytics.Interfaces;
using StudyPulse.Application.Modules.Gamification.DTOs;
using StudyPulse.Application.Modules.Gamification.Interfaces;
using StudyPulse.Application.Modules.Notifications.DTOs;
using StudyPulse.Application.Modules.Notifications.Interfaces;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ICurrentUserService _currentUser;

    public AnalyticsController(IAnalyticsService analyticsService, ICurrentUserService currentUser)
    {
        _analyticsService = analyticsService;
        _currentUser = currentUser;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<StudentDashboardAnalyticsDto>> GetDashboardAsync(CancellationToken cancellationToken) =>
        Ok(await _analyticsService.GetDashboardAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportCsvAsync([FromQuery] int days = 30, CancellationToken cancellationToken = default)
    {
        var bytes = await _analyticsService.ExportStudySummaryCsvAsync(_currentUser.GetRequiredUserId(), days, cancellationToken);
        return File(bytes, "text/csv; charset=utf-8", $"studypulse-rapor-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class GamificationController : ControllerBase
{
    private readonly IGamificationService _gamificationService;
    private readonly ISocialService _socialService;
    private readonly ICurrentUserService _currentUser;

    public GamificationController(
        IGamificationService gamificationService,
        ISocialService socialService,
        ICurrentUserService currentUser)
    {
        _gamificationService = gamificationService;
        _socialService = socialService;
        _currentUser = currentUser;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<GamificationSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken) =>
        Ok(await _gamificationService.GetSummaryAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpGet("friends")]
    public async Task<ActionResult<IReadOnlyList<FriendDto>>> GetFriendsAsync(CancellationToken cancellationToken) =>
        Ok(await _socialService.GetFriendsAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPost("friends")]
    public async Task<ActionResult<FriendDto>> SendFriendRequestAsync(
        [FromBody] SendFriendRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _socialService.SendFriendRequestAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPost("friends/{friendshipId:guid}/respond")]
    public async Task<IActionResult> RespondFriendRequestAsync(
        Guid friendshipId,
        [FromQuery] bool accept,
        CancellationToken cancellationToken)
    {
        await _socialService.RespondToFriendRequestAsync(_currentUser.GetRequiredUserId(), friendshipId, accept, cancellationToken);
        return NoContent();
    }

    [HttpGet("leaderboard")]
    public async Task<ActionResult<IReadOnlyList<LeaderboardEntryDto>>> GetLeaderboardAsync(CancellationToken cancellationToken) =>
        Ok(await _socialService.GetWeeklyLeaderboardAsync(_currentUser.GetRequiredUserId(), cancellationToken));
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(INotificationService notificationService, ICurrentUserService currentUser)
    {
        _notificationService = notificationService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetAllAsync(
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default) =>
        Ok(await _notificationService.GetMyNotificationsAsync(_currentUser.GetRequiredUserId(), unreadOnly, cancellationToken));

    [HttpPatch("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkReadAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        await _notificationService.MarkAsReadAsync(_currentUser.GetRequiredUserId(), notificationId, cancellationToken);
        return NoContent();
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllReadAsync(CancellationToken cancellationToken)
    {
        await _notificationService.MarkAllAsReadAsync(_currentUser.GetRequiredUserId(), cancellationToken);
        return NoContent();
    }
}

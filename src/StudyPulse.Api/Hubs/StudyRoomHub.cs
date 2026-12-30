using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;

namespace StudyPulse.Api.Hubs;

[Authorize]
public sealed class StudyRoomHub : Hub
{
    private readonly IEntityAccessValidator _accessValidator;

    public StudyRoomHub(IEntityAccessValidator accessValidator)
    {
        _accessValidator = accessValidator;
    }

    public async Task JoinRoomGroupAsync(Guid roomId)
    {
        var rawId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
        {
            throw new UnauthorizedAppException("Oturum bilgisi doğrulanamadı.");
        }

        await _accessValidator.EnsureActiveRoomParticipantAsync(userId, roomId, Context.ConnectionAborted);
        await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(roomId), Context.ConnectionAborted);
    }

    public async Task LeaveRoomGroupAsync(Guid roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetGroupName(roomId), Context.ConnectionAborted);
    }

    public static string GetGroupName(Guid roomId) => $"room-{roomId}";
}

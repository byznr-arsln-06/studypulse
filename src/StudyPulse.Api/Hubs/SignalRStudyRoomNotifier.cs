using Microsoft.AspNetCore.SignalR;
using StudyPulse.Application.Modules.Rooms.DTOs;
using StudyPulse.Application.Modules.Rooms.Interfaces;

namespace StudyPulse.Api.Hubs;

public sealed class SignalRStudyRoomNotifier : IStudyRoomRealtimeNotifier
{
    private readonly IHubContext<StudyRoomHub> _hubContext;

    public SignalRStudyRoomNotifier(IHubContext<StudyRoomHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyRoomUpdatedAsync(StudyRoomDto room, CancellationToken cancellationToken = default) =>
        _hubContext.Clients
            .Group(StudyRoomHub.GetGroupName(room.Id))
            .SendAsync("RoomUpdated", room, cancellationToken);

    public Task NotifyMessageReceivedAsync(StudyRoomMessageDto message, CancellationToken cancellationToken = default) =>
        _hubContext.Clients
            .Group(StudyRoomHub.GetGroupName(message.StudyRoomId))
            .SendAsync("RoomMessageReceived", message, cancellationToken);
}

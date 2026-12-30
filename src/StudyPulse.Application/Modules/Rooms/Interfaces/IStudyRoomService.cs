using StudyPulse.Application.Modules.Rooms.DTOs;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Rooms.Interfaces;

public interface IStudyRoomService
{
    Task<IReadOnlyList<StudyRoomDto>> GetActiveRoomsAsync(ExamType? examType, CancellationToken cancellationToken = default);
    Task<StudyRoomDto> GetRoomByIdAsync(Guid roomId, Guid requesterId, CancellationToken cancellationToken = default);
    Task<StudyRoomDto> CreateRoomAsync(Guid hostUserId, CreateStudyRoomRequest request, CancellationToken cancellationToken = default);
    Task<StudyRoomDto> JoinRoomAsync(Guid userId, Guid roomId, JoinStudyRoomRequest request, CancellationToken cancellationToken = default);
    Task LeaveRoomAsync(Guid userId, Guid roomId, CancellationToken cancellationToken = default);
    Task UpdateParticipantStatusAsync(Guid userId, Guid roomId, RoomParticipantStatus status, string? currentSubjectName, CancellationToken cancellationToken = default);
    Task<StudyRoomDto> ControlRoomTimerAsync(Guid hostUserId, Guid roomId, bool start, bool isBreakPhase, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudyRoomMessageDto>> GetRecentMessagesAsync(Guid roomId, Guid userId, CancellationToken cancellationToken = default);
    Task<StudyRoomMessageDto> SendMessageAsync(Guid userId, Guid roomId, SendRoomMessageRequest request, CancellationToken cancellationToken = default);
}

public interface IStudyRoomRealtimeNotifier
{
    Task NotifyRoomUpdatedAsync(StudyRoomDto room, CancellationToken cancellationToken = default);
    Task NotifyMessageReceivedAsync(StudyRoomMessageDto message, CancellationToken cancellationToken = default);
}

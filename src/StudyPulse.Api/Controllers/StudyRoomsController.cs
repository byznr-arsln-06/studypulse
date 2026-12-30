using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Rooms.DTOs;
using StudyPulse.Application.Modules.Rooms.Interfaces;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/rooms")]
[Authorize]
public sealed class StudyRoomsController : ControllerBase
{
    private readonly IStudyRoomService _roomService;
    private readonly ICurrentUserService _currentUser;

    public StudyRoomsController(IStudyRoomService roomService, ICurrentUserService currentUser)
    {
        _roomService = roomService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudyRoomDto>>> GetActiveAsync(
        [FromQuery] ExamType? examType,
        CancellationToken cancellationToken) =>
        Ok(await _roomService.GetActiveRoomsAsync(examType, cancellationToken));

    [HttpGet("{roomId:guid}")]
    public async Task<ActionResult<StudyRoomDto>> GetByIdAsync(Guid roomId, CancellationToken cancellationToken) =>
        Ok(await _roomService.GetRoomByIdAsync(roomId, _currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<StudyRoomDto>> CreateAsync(
        [FromBody] CreateStudyRoomRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _roomService.CreateRoomAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPost("{roomId:guid}/join")]
    public async Task<ActionResult<StudyRoomDto>> JoinAsync(
        Guid roomId,
        [FromBody] JoinStudyRoomRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _roomService.JoinRoomAsync(_currentUser.GetRequiredUserId(), roomId, request, cancellationToken));

    [HttpPost("{roomId:guid}/leave")]
    public async Task<IActionResult> LeaveAsync(Guid roomId, CancellationToken cancellationToken)
    {
        await _roomService.LeaveRoomAsync(_currentUser.GetRequiredUserId(), roomId, cancellationToken);
        return NoContent();
    }

    [HttpPut("{roomId:guid}/status")]
    public async Task<IActionResult> UpdateStatusAsync(
        Guid roomId,
        [FromBody] UpdateRoomStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _roomService.UpdateParticipantStatusAsync(
            _currentUser.GetRequiredUserId(),
            roomId,
            request.Status,
            request.CurrentSubjectName,
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{roomId:guid}/timer")]
    public async Task<ActionResult<StudyRoomDto>> ControlTimerAsync(
        Guid roomId,
        [FromBody] ControlRoomTimerRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _roomService.ControlRoomTimerAsync(
            _currentUser.GetRequiredUserId(),
            roomId,
            request.Start,
            request.IsBreakPhase,
            cancellationToken));

    [HttpGet("{roomId:guid}/messages")]
    public async Task<ActionResult<IReadOnlyList<StudyRoomMessageDto>>> GetMessagesAsync(Guid roomId, CancellationToken cancellationToken) =>
        Ok(await _roomService.GetRecentMessagesAsync(roomId, _currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPost("{roomId:guid}/messages")]
    public async Task<ActionResult<StudyRoomMessageDto>> SendMessageAsync(
        Guid roomId,
        [FromBody] SendRoomMessageRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _roomService.SendMessageAsync(_currentUser.GetRequiredUserId(), roomId, request, cancellationToken));

    public sealed record UpdateRoomStatusRequest(RoomParticipantStatus Status, string? CurrentSubjectName);
    public sealed record ControlRoomTimerRequest(bool Start, bool IsBreakPhase);
}

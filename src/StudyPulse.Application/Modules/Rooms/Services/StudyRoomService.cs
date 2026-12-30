using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Billing.Interfaces;
using StudyPulse.Application.Modules.Rooms.DTOs;
using StudyPulse.Application.Modules.Rooms.Interfaces;
using StudyPulse.Domain.Entities.Rooms;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Rooms.Services;

public sealed class StudyRoomService : IStudyRoomService
{
    private readonly IAppDbContext _dbContext;
    private readonly IQuotaChecker _quotaChecker;
    private readonly IStudyRoomRealtimeNotifier _notifier;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<StudyRoomService> _logger;

    public StudyRoomService(
        IAppDbContext dbContext,
        IQuotaChecker quotaChecker,
        IStudyRoomRealtimeNotifier notifier,
        IDateTimeProvider dateTimeProvider,
        ILogger<StudyRoomService> logger)
    {
        _dbContext = dbContext;
        _quotaChecker = quotaChecker;
        _notifier = notifier;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StudyRoomDto>> GetActiveRoomsAsync(ExamType? examType, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StudyRooms
            .AsNoTracking()
            .Include(r => r.HostUser)
            .Include(r => r.Participants.Where(p => p.LeftAtUtc == null))
                .ThenInclude(p => p.User)
            .Where(r => r.IsActive);

        if (examType.HasValue)
        {
            query = query.Where(r => r.ExamType == examType.Value);
        }

        var rooms = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return rooms.Select(r => MapRoom(r, includeAccessCode: false)).ToList();
    }

    public async Task<StudyRoomDto> GetRoomByIdAsync(Guid roomId, Guid requesterId, CancellationToken cancellationToken = default)
    {
        var room = await LoadRoomAsync(roomId, cancellationToken)
            ?? throw new NotFoundException("Çalışma odası bulunamadı.");

        return MapRoom(room, includeAccessCode: room.HostUserId == requesterId);
    }

    public async Task<StudyRoomDto> CreateRoomAsync(Guid hostUserId, CreateStudyRoomRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationAppException("Oda adı zorunludur.");
        }

        if (request.IsPrivate)
        {
            await _quotaChecker.EnsureCanCreatePrivateRoomAsync(hostUserId, cancellationToken);
        }

        var room = new StudyRoom
        {
            HostUserId = hostUserId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            ExamType = request.ExamType,
            IsPrivate = request.IsPrivate,
            AccessCode = request.IsPrivate ? CodeGenerator.GenerateCode(6) : null,
            MaxCapacity = Math.Clamp(request.MaxCapacity, 2, 50),
            PomodoroMinutes = Math.Clamp(request.PomodoroMinutes, 10, 120),
            BreakMinutes = Math.Clamp(request.BreakMinutes, 2, 30),
            IsActive = true
        };

        _dbContext.StudyRooms.Add(room);
        _dbContext.StudyRoomParticipants.Add(new StudyRoomParticipant
        {
            StudyRoomId = room.Id,
            UserId = hostUserId,
            Status = RoomParticipantStatus.Studying,
            JoinedAtUtc = _dateTimeProvider.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Çalışma odası açıldı: {RoomId}, Kurucu: {HostId}", room.Id, hostUserId);

        var loaded = await LoadRoomAsync(room.Id, cancellationToken)
            ?? throw new NotFoundException("Çalışma odası yüklenemedi.");
        return MapRoom(loaded, includeAccessCode: true);
    }

    public async Task<StudyRoomDto> JoinRoomAsync(Guid userId, Guid roomId, JoinStudyRoomRequest request, CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.StudyRooms
            .AsNoTracking()
            .Where(r => r.Id == roomId && r.IsActive)
            .Select(r => new
            {
                r.Id,
                r.HostUserId,
                r.IsPrivate,
                r.AccessCode,
                r.MaxCapacity,
                ActiveCount = r.Participants.Count(p => p.LeftAtUtc == null),
                IsAlreadyIn = r.Participants.Any(p => p.UserId == userId && p.LeftAtUtc == null)
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Aktif çalışma odası bulunamadı.");

        if (!room.IsAlreadyIn)
        {
            if (room.IsPrivate && !string.Equals(room.AccessCode, request.AccessCode?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenException("Özel oda erişim kodu hatalı.");
            }

            if (room.ActiveCount >= room.MaxCapacity)
            {
                throw new ConflictAppException("Çalışma odası maksimum kapasiteye ulaştı.");
            }

            _dbContext.StudyRoomParticipants.Add(new StudyRoomParticipant
            {
                StudyRoomId = room.Id,
                UserId = userId,
                Status = RoomParticipantStatus.Studying,
                CurrentSubjectName = request.CurrentSubjectName?.Trim(),
                JoinedAtUtc = _dateTimeProvider.UtcNow
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var loaded = await LoadRoomAsync(roomId, cancellationToken)
            ?? throw new NotFoundException("Çalışma odası bulunamadı.");
        var dto = MapRoom(loaded, includeAccessCode: room.HostUserId == userId);
        await _notifier.NotifyRoomUpdatedAsync(dto, cancellationToken);
        return dto;
    }

    public async Task LeaveRoomAsync(Guid userId, Guid roomId, CancellationToken cancellationToken = default)
    {
        var participant = await _dbContext.StudyRoomParticipants
            .FirstOrDefaultAsync(p => p.StudyRoomId == roomId && p.UserId == userId && p.LeftAtUtc == null, cancellationToken);

        if (participant is null)
        {
            return;
        }

        participant.LeftAtUtc = _dateTimeProvider.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var room = await LoadRoomAsync(roomId, cancellationToken);
        if (room is not null)
        {
            await _notifier.NotifyRoomUpdatedAsync(MapRoom(room, includeAccessCode: false), cancellationToken);
        }
    }

    public async Task UpdateParticipantStatusAsync(
        Guid userId,
        Guid roomId,
        RoomParticipantStatus status,
        string? currentSubjectName,
        CancellationToken cancellationToken = default)
    {
        var participant = await _dbContext.StudyRoomParticipants
            .FirstOrDefaultAsync(p => p.StudyRoomId == roomId && p.UserId == userId && p.LeftAtUtc == null, cancellationToken)
            ?? throw new NotFoundException("Odada aktif katılımınız bulunamadı.");

        participant.Status = status;
        participant.CurrentSubjectName = currentSubjectName?.Trim();
        participant.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var room = await LoadRoomAsync(roomId, cancellationToken);
        if (room is not null)
        {
            await _notifier.NotifyRoomUpdatedAsync(MapRoom(room, includeAccessCode: false), cancellationToken);
        }
    }

    public async Task<StudyRoomDto> ControlRoomTimerAsync(Guid hostUserId, Guid roomId, bool start, bool isBreakPhase, CancellationToken cancellationToken = default)
    {
        var room = await _dbContext.StudyRooms
            .FirstOrDefaultAsync(r => r.Id == roomId && r.IsActive, cancellationToken)
            ?? throw new NotFoundException("Çalışma odası bulunamadı.");

        if (room.HostUserId != hostUserId)
        {
            throw new ForbiddenException("Oda sayacını yalnızca oda kurucusu yönetebilir.");
        }

        room.IsBreakPhase = isBreakPhase;
        room.TimerStartedAtUtc = start ? _dateTimeProvider.UtcNow : null;
        room.UpdatedAtUtc = _dateTimeProvider.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadRoomAsync(roomId, cancellationToken)
            ?? throw new NotFoundException("Çalışma odası bulunamadı.");
        var dto = MapRoom(loaded, includeAccessCode: true);
        await _notifier.NotifyRoomUpdatedAsync(dto, cancellationToken);
        return dto;
    }

    public async Task<IReadOnlyList<StudyRoomMessageDto>> GetRecentMessagesAsync(Guid roomId, Guid userId, CancellationToken cancellationToken = default)
    {
        var isMember = await _dbContext.StudyRoomParticipants
            .AsNoTracking()
            .AnyAsync(p => p.StudyRoomId == roomId && p.UserId == userId && p.LeftAtUtc == null, cancellationToken);

        if (!isMember)
        {
            throw new ForbiddenException("Mesajları görmek için odaya katılmalısınız.");
        }

        return await _dbContext.StudyRoomMessages
            .AsNoTracking()
            .Where(m => m.StudyRoomId == roomId)
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(50)
            .OrderBy(m => m.CreatedAtUtc)
            .Select(m => new StudyRoomMessageDto(
                m.Id,
                m.StudyRoomId,
                m.UserId,
                m.User.FullName,
                m.Content,
                m.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudyRoomMessageDto> SendMessageAsync(Guid userId, Guid roomId, SendRoomMessageRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new ValidationAppException("Mesaj boş olamaz.");
        }

        var isMember = await _dbContext.StudyRoomParticipants
            .AsNoTracking()
            .AnyAsync(p => p.StudyRoomId == roomId && p.UserId == userId && p.LeftAtUtc == null, cancellationToken);

        if (!isMember)
        {
            throw new ForbiddenException("Mesaj göndermek için odaya katılmalısınız.");
        }

        var message = new StudyRoomMessage
        {
            StudyRoomId = roomId,
            UserId = userId,
            Content = request.Content.Trim()
        };

        _dbContext.StudyRoomMessages.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var senderName = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstAsync(cancellationToken);

        var dto = new StudyRoomMessageDto(message.Id, roomId, userId, senderName, message.Content, message.CreatedAtUtc);
        await _notifier.NotifyMessageReceivedAsync(dto, cancellationToken);
        return dto;
    }

    private async Task<StudyRoom?> LoadRoomAsync(Guid roomId, CancellationToken cancellationToken) =>
        await _dbContext.StudyRooms
            .AsNoTracking()
            .Include(r => r.HostUser)
            .Include(r => r.Participants.Where(p => p.LeftAtUtc == null))
                .ThenInclude(p => p.User)
            .FirstOrDefaultAsync(r => r.Id == roomId, cancellationToken);

    private static StudyRoomDto MapRoom(StudyRoom room, bool includeAccessCode)
    {
        var activeParticipants = room.Participants
            .Where(p => p.LeftAtUtc is null)
            .Select(p => new StudyRoomParticipantDto(
                p.UserId,
                p.User.FullName,
                p.Status,
                p.CurrentSubjectName,
                p.JoinedAtUtc))
            .ToList();

        return new StudyRoomDto(
            room.Id,
            room.HostUserId,
            room.HostUser.FullName,
            room.Name,
            room.Description,
            room.ExamType,
            room.IsPrivate,
            includeAccessCode ? room.AccessCode : null,
            room.MaxCapacity,
            activeParticipants.Count,
            room.PomodoroMinutes,
            room.BreakMinutes,
            room.IsActive,
            room.TimerStartedAtUtc,
            room.IsBreakPhase,
            activeParticipants);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Coaching.DTOs;
using StudyPulse.Application.Modules.Coaching.Interfaces;
using StudyPulse.Application.Modules.Notifications.Interfaces;
using StudyPulse.Domain.Entities.Coaching;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Entities.Planner;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Coaching.Services;

internal static class CoachingLinkQueries
{
    public static async Task<User> FindActiveStudentByInviteCodeAsync(
        IAppDbContext dbContext,
        string inviteCode,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(inviteCode))
        {
            throw new ValidationAppException("Öğrenci davet kodu zorunludur.");
        }

        var code = inviteCode.Trim().ToUpperInvariant();
        return await dbContext.Users
            .AsNoTracking()
            .Include(u => u.ExamProfile)
            .FirstOrDefaultAsync(u => u.InviteCode == code && u.Role == UserRole.Student && u.IsActive, cancellationToken)
            ?? throw new NotFoundException("Bu davet koduna ait aktif bir öğrenci bulunamadı.");
    }

    public static LinkedStudentSummaryDto MapInitialLinkSummary(Guid linkId, User student, LinkStatus status) =>
        new(
            linkId,
            student.Id,
            student.FullName,
            student.Email,
            student.ExamProfile?.TargetExam,
            student.ExamProfile?.ScoreBranch,
            status,
            0,
            0,
            null);
}

public sealed class CoachingService : ICoachingService
{
    private readonly IAppDbContext _dbContext;
    private readonly IEntityAccessValidator _accessValidator;
    private readonly INotificationService _notificationService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<CoachingService> _logger;

    public CoachingService(
        IAppDbContext dbContext,
        IEntityAccessValidator accessValidator,
        INotificationService notificationService,
        IDateTimeProvider dateTimeProvider,
        ILogger<CoachingService> logger)
    {
        _dbContext = dbContext;
        _accessValidator = accessValidator;
        _notificationService = notificationService;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<LinkedStudentSummaryDto> RequestStudentLinkAsync(
        Guid coachId,
        LinkStudentRequest request,
        CancellationToken cancellationToken = default)
    {
        var student = await CoachingLinkQueries.FindActiveStudentByInviteCodeAsync(_dbContext, request.StudentInviteCode, cancellationToken);

        var existing = await _dbContext.CoachStudentLinks
            .AsNoTracking()
            .AnyAsync(l => l.CoachId == coachId && l.StudentId == student.Id && l.Status != LinkStatus.Revoked, cancellationToken);

        if (existing)
        {
            throw new ConflictAppException("Bu öğrenci ile zaten bağlantı talebiniz veya aktif bağlantınız bulunuyor.");
        }

        var link = new CoachStudentLink { CoachId = coachId, StudentId = student.Id, Status = LinkStatus.Pending };
        _dbContext.CoachStudentLinks.Add(link);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateNotificationAsync(
            student.Id,
            NotificationType.System,
            "Yeni Koç Bağlantı İsteği",
            "Bir koç/öğretmen hesabınıza bağlanmak istiyor. Koçluk sekmesinden onaylayabilirsiniz.",
            cancellationToken);

        _logger.LogInformation("Koç öğrenci bağlantı isteği gönderdi: {CoachId} -> {StudentId}", coachId, student.Id);
        return CoachingLinkQueries.MapInitialLinkSummary(link.Id, student, link.Status);
    }

    public async Task<IReadOnlyList<LinkedStudentSummaryDto>> GetMyStudentsAsync(Guid coachId, CancellationToken cancellationToken = default)
    {
        var links = await _dbContext.CoachStudentLinks
            .AsNoTracking()
            .Include(l => l.Student)
                .ThenInclude(s => s.ExamProfile)
            .Where(l => l.CoachId == coachId && l.Status != LinkStatus.Revoked)
            .ToListAsync(cancellationToken);

        if (links.Count == 0)
        {
            return [];
        }

        var studentIds = links.Select(l => l.StudentId).Distinct().ToList();
        return await BuildStudentSummariesAsync(links, studentIds, cancellationToken);
    }

    public async Task<AssignedTaskDto> AssignTaskAsync(Guid coachId, CreateAssignedTaskRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Ödev başlığı zorunludur.");
        }

        var isLinked = await _dbContext.CoachStudentLinks
            .AsNoTracking()
            .AnyAsync(l => l.CoachId == coachId && l.StudentId == request.StudentId && l.Status == LinkStatus.Active, cancellationToken);

        if (!isLinked)
        {
            throw new ForbiddenException("Yalnızca aktif bağlantınız olan öğrencilere ödev atayabilirsiniz.");
        }

        await _accessValidator.EnsureSubjectAccessibleAsync(request.StudentId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(request.StudentId, request.TopicId, request.SubjectId, cancellationToken);

        var dueDateUtc = request.DueDateUtc.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(request.DueDateUtc, DateTimeKind.Utc)
            : request.DueDateUtc.ToUniversalTime();

        var task = new AssignedTask
        {
            CoachId = coachId,
            StudentId = request.StudentId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            Title = request.Title.Trim(),
            CoachNote = request.CoachNote?.Trim(),
            TargetQuestionCount = request.TargetQuestionCount,
            TargetMinutes = request.TargetMinutes,
            DueDateUtc = dueDateUtc,
            Status = AssignmentStatus.Assigned
        };

        _dbContext.AssignedTasks.Add(task);
        _dbContext.StudyPlanItems.Add(new StudyPlanItem
        {
            UserId = request.StudentId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            AssignedTaskId = task.Id,
            Title = $"[Koç Ödevi] {task.Title}",
            PlannedDate = DateOnly.FromDateTime(dueDateUtc),
            PlannedMinutes = Math.Clamp(request.TargetMinutes ?? 45, 15, 360)
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateNotificationAsync(
            request.StudentId,
            NotificationType.CoachAssignment,
            "Yeni Koç Ödevi",
            $"Koçunuz yeni bir görev atadı: {task.Title}",
            cancellationToken);

        _logger.LogInformation("Koç ödevi atandı: {TaskId}, Öğrenci: {StudentId}", task.Id, request.StudentId);
        return await GetSingleTaskDtoAsync(task.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<AssignedTaskDto>> GetTasksForCoachAsync(Guid coachId, Guid? studentId, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AssignedTasks
            .AsNoTracking()
            .Where(t => t.CoachId == coachId);

        if (studentId.HasValue)
        {
            query = query.Where(t => t.StudentId == studentId.Value);
        }

        return await ProjectTasks(query).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AssignedTaskDto>> GetMyAssignedTasksAsync(Guid studentId, CancellationToken cancellationToken = default) =>
        await ProjectTasks(_dbContext.AssignedTasks.AsNoTracking().Where(t => t.StudentId == studentId))
            .ToListAsync(cancellationToken);

    public async Task<AssignedTaskDto> UpdateTaskStatusAsync(Guid studentId, Guid taskId, AssignmentStatus status, CancellationToken cancellationToken = default)
    {
        var task = await _dbContext.AssignedTasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.StudentId == studentId, cancellationToken)
            ?? throw new NotFoundException("Atanan görev bulunamadı.");

        var now = _dateTimeProvider.UtcNow;
        task.Status = status;
        task.CompletedAtUtc = status == AssignmentStatus.Completed ? now : null;
        task.UpdatedAtUtc = now;

        var linkedPlan = await _dbContext.StudyPlanItems
            .FirstOrDefaultAsync(p => p.AssignedTaskId == task.Id, cancellationToken);

        if (linkedPlan is not null)
        {
            linkedPlan.IsCompleted = status == AssignmentStatus.Completed;
            linkedPlan.UpdatedAtUtc = now;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetSingleTaskDtoAsync(task.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<PendingLinkRequestDto>> GetPendingRequestsForStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var coachRequests = await _dbContext.CoachStudentLinks
            .AsNoTracking()
            .Where(l => l.StudentId == studentId && l.Status == LinkStatus.Pending)
            .Select(l => new PendingLinkRequestDto(l.Id, l.CoachId, l.Coach.FullName, "Coach", l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var parentRequests = await _dbContext.ParentStudentLinks
            .AsNoTracking()
            .Where(l => l.StudentId == studentId && l.Status == LinkStatus.Pending)
            .Select(l => new PendingLinkRequestDto(l.Id, l.ParentId, l.Parent.FullName, "Parent", l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return coachRequests.Concat(parentRequests).OrderByDescending(r => r.RequestedAtUtc).ToList();
    }

    public async Task RespondToCoachLinkAsync(Guid studentId, Guid linkId, bool accept, CancellationToken cancellationToken = default)
    {
        var link = await _dbContext.CoachStudentLinks
            .FirstOrDefaultAsync(l => l.Id == linkId && l.StudentId == studentId, cancellationToken)
            ?? throw new NotFoundException("Koç bağlantı talebi bulunamadı.");

        link.Status = accept ? LinkStatus.Active : LinkStatus.Revoked;
        link.UpdatedAtUtc = _dateTimeProvider.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<LinkedStudentSummaryDto>> BuildStudentSummariesAsync(
        IReadOnlyList<CoachStudentLink> links,
        List<Guid> studentIds,
        CancellationToken cancellationToken)
    {
        var sevenDaysAgo = _dateTimeProvider.UtcNow.AddDays(-7);

        var statsMap = await _dbContext.UserStats
            .AsNoTracking()
            .Where(s => studentIds.Contains(s.UserId))
            .ToDictionaryAsync(s => s.UserId, cancellationToken);

        var minutesMap = await _dbContext.StudySessions
            .AsNoTracking()
            .Where(s => studentIds.Contains(s.UserId) && s.StartedAtUtc >= sevenDaysAgo)
            .GroupBy(s => s.UserId)
            .Select(g => new { UserId = g.Key, Minutes = g.Sum(x => x.NetStudyMinutes) })
            .ToDictionaryAsync(x => x.UserId, x => x.Minutes, cancellationToken);

        var latestMocks = await _dbContext.MockExams
            .AsNoTracking()
            .Where(m => studentIds.Contains(m.UserId))
            .GroupBy(m => m.UserId)
            .Select(g => new { UserId = g.Key, LatestNet = g.OrderByDescending(m => m.ExamDate).Select(m => (decimal?)m.TotalNet).FirstOrDefault() })
            .ToDictionaryAsync(x => x.UserId, x => x.LatestNet, cancellationToken);

        return links.Select(l =>
        {
            statsMap.TryGetValue(l.StudentId, out var stat);
            return new LinkedStudentSummaryDto(
                l.Id,
                l.StudentId,
                l.Student.FullName,
                l.Student.Email,
                l.Student.ExamProfile?.TargetExam,
                l.Student.ExamProfile?.ScoreBranch,
                l.Status,
                stat?.CurrentStreakDays ?? 0,
                minutesMap.GetValueOrDefault(l.StudentId, 0),
                latestMocks.GetValueOrDefault(l.StudentId));
        }).ToList();
    }

    private async Task<AssignedTaskDto> GetSingleTaskDtoAsync(Guid taskId, CancellationToken cancellationToken) =>
        await ProjectTasks(_dbContext.AssignedTasks.AsNoTracking().Where(t => t.Id == taskId)).FirstAsync(cancellationToken);

    private static IQueryable<AssignedTaskDto> ProjectTasks(IQueryable<AssignedTask> query) =>
        query
            .OrderByDescending(t => t.DueDateUtc)
            .Select(t => new AssignedTaskDto(
                t.Id,
                t.CoachId,
                t.Coach.FullName,
                t.StudentId,
                t.Student.FullName,
                t.SubjectId,
                t.Subject != null ? t.Subject.Name : null,
                t.TopicId,
                t.Topic != null ? t.Topic.Name : null,
                t.Title,
                t.CoachNote,
                t.TargetQuestionCount,
                t.TargetMinutes,
                t.DueDateUtc,
                t.Status,
                t.CompletedAtUtc));
}

public sealed class ParentPortalService : IParentPortalService
{
    private readonly IAppDbContext _dbContext;
    private readonly INotificationService _notificationService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ParentPortalService(
        IAppDbContext dbContext,
        INotificationService notificationService,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _notificationService = notificationService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<LinkedStudentSummaryDto> RequestStudentLinkAsync(Guid parentId, LinkStudentRequest request, CancellationToken cancellationToken = default)
    {
        var student = await CoachingLinkQueries.FindActiveStudentByInviteCodeAsync(_dbContext, request.StudentInviteCode, cancellationToken);

        var exists = await _dbContext.ParentStudentLinks
            .AsNoTracking()
            .AnyAsync(l => l.ParentId == parentId && l.StudentId == student.Id && l.Status != LinkStatus.Revoked, cancellationToken);

        if (exists)
        {
            throw new ConflictAppException("Bu öğrenci ile zaten veli bağlantısı mevcut.");
        }

        var link = new ParentStudentLink { ParentId = parentId, StudentId = student.Id, Status = LinkStatus.Pending };
        _dbContext.ParentStudentLinks.Add(link);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateNotificationAsync(
            student.Id,
            NotificationType.System,
            "Yeni Veli Bağlantı İsteği",
            "Bir veli ilerleme özetinizi takip etmek istiyor. Onay ekranından yanıt verebilirsiniz.",
            cancellationToken);

        return CoachingLinkQueries.MapInitialLinkSummary(link.Id, student, link.Status);
    }

    public async Task<IReadOnlyList<ParentStudentOverviewDto>> GetLinkedChildrenOverviewAsync(Guid parentId, CancellationToken cancellationToken = default)
    {
        var activeLinks = await _dbContext.ParentStudentLinks
            .AsNoTracking()
            .Include(l => l.Student)
                .ThenInclude(s => s.ExamProfile)
            .Where(l => l.ParentId == parentId && l.Status == LinkStatus.Active)
            .ToListAsync(cancellationToken);

        if (activeLinks.Count == 0)
        {
            return [];
        }

        return await BuildParentOverviewsAsync(activeLinks, cancellationToken);
    }

    public async Task RespondToParentLinkAsync(Guid studentId, Guid linkId, bool accept, CancellationToken cancellationToken = default)
    {
        var link = await _dbContext.ParentStudentLinks
            .FirstOrDefaultAsync(l => l.Id == linkId && l.StudentId == studentId, cancellationToken)
            ?? throw new NotFoundException("Veli bağlantı talebi bulunamadı.");

        link.Status = accept ? LinkStatus.Active : LinkStatus.Revoked;
        link.UpdatedAtUtc = _dateTimeProvider.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ParentStudentOverviewDto>> BuildParentOverviewsAsync(
        IReadOnlyList<ParentStudentLink> activeLinks,
        CancellationToken cancellationToken)
    {
        var studentIds = activeLinks.Select(l => l.StudentId).Distinct().ToList();
        var todayUtc = _dateTimeProvider.UtcNow.Date;
        var weekAgoUtc = todayUtc.AddDays(-7);
        var weekAgoDate = _dateTimeProvider.TodayUtc.AddDays(-7);
        var mockCutoffDate = _dateTimeProvider.TodayUtc.AddDays(-90);

        var statsMap = await _dbContext.UserStats
            .AsNoTracking()
            .Where(s => studentIds.Contains(s.UserId))
            .ToDictionaryAsync(s => s.UserId, cancellationToken);

        var sessions = await _dbContext.StudySessions
            .AsNoTracking()
            .Where(s => studentIds.Contains(s.UserId) && s.StartedAtUtc >= weekAgoUtc)
            .Select(s => new { s.UserId, s.StartedAtUtc, s.NetStudyMinutes })
            .ToListAsync(cancellationToken);

        var questionsMap = await _dbContext.DailyPracticeLogs
            .AsNoTracking()
            .Where(l => studentIds.Contains(l.UserId) && l.PracticeDate >= weekAgoDate)
            .GroupBy(l => l.UserId)
            .Select(g => new { UserId = g.Key, Total = g.Sum(x => x.CorrectCount + x.WrongCount + x.BlankCount) })
            .ToDictionaryAsync(x => x.UserId, x => x.Total, cancellationToken);

        var assignments = await _dbContext.AssignedTasks
            .AsNoTracking()
            .Where(t => studentIds.Contains(t.StudentId))
            .Select(t => new { t.StudentId, t.Status })
            .ToListAsync(cancellationToken);

        var recentMocks = await _dbContext.MockExams
            .AsNoTracking()
            .Where(m => studentIds.Contains(m.UserId) && m.ExamDate >= mockCutoffDate)
            .OrderByDescending(m => m.ExamDate)
            .Select(m => new { m.UserId, m.Title, m.ExamDate, m.TotalNet })
            .ToListAsync(cancellationToken);

        return activeLinks.Select(link =>
        {
            var sid = link.StudentId;
            statsMap.TryGetValue(sid, out var stat);
            var studentSessions = sessions.Where(s => s.UserId == sid).ToList();
            var studentTasks = assignments.Where(a => a.StudentId == sid).ToList();
            var mocks = recentMocks
                .Where(m => m.UserId == sid)
                .Take(5)
                .Select(m => new RecentMockSummaryDto(m.Title, m.ExamDate, m.TotalNet))
                .ToList();

            return new ParentStudentOverviewDto(
                sid,
                link.Student.FullName,
                link.Student.ExamProfile?.TargetExam,
                stat?.CurrentStreakDays ?? 0,
                studentSessions.Where(s => s.StartedAtUtc >= todayUtc).Sum(s => s.NetStudyMinutes),
                studentSessions.Sum(s => s.NetStudyMinutes),
                questionsMap.GetValueOrDefault(sid, 0),
                studentTasks.Count(t => t.Status == AssignmentStatus.Completed),
                studentTasks.Count(t => t.Status is AssignmentStatus.Assigned or AssignmentStatus.InProgress),
                mocks);
        }).ToList();
    }
}

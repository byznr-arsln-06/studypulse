using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Billing.Services;
using StudyPulse.Application.Modules.Coaching.DTOs;
using StudyPulse.Application.Modules.Coaching.Services;
using StudyPulse.Application.Modules.Gamification.Services;
using StudyPulse.Application.Modules.Notifications.Services;
using StudyPulse.Domain.Entities.Coaching;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Entities.Rooms;
using StudyPulse.Domain.Enums;
using StudyPulse.Infrastructure.Persistence;

namespace StudyPulse.UnitTests;

public sealed class DomainWorkflowTests
{
    private sealed class FakeDateTimeProvider : IDateTimeProvider
    {
        public DateTime UtcNow { get; set; } = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);
        public DateOnly TodayUtc => DateOnly.FromDateTime(UtcNow);
    }

    private static AppDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"StudyPulse_Unit_{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task QuotaChecker_ShouldThrowQuotaExceeded_WhenFreePlanPrivateRoomLimitReached()
    {
        await using var db = CreateInMemoryDb();
        var clock = new FakeDateTimeProvider();

        var freePlan = new SubscriptionPlan
        {
            Code = PlanCode.Free,
            Name = "Free",
            MonthlyPriceTry = 0,
            MaxPrivateRooms = 1,
            DailyAiLimit = 3,
            MaxStorageMb = 25
        };
        var user = new User { FullName = "Ali", Email = "ali@test.com", PasswordHash = "hash", Role = UserRole.Student };
        db.SubscriptionPlans.Add(freePlan);
        db.Users.Add(user);
        db.StudyRooms.Add(new StudyRoom { HostUserId = user.Id, Name = "Oda 1", IsPrivate = true, IsActive = true });
        await db.SaveChangesAsync();

        var quotaChecker = new QuotaChecker(db, new ActivePlanResolver(db), clock);

        await Assert.ThrowsAsync<QuotaExceededException>(() => quotaChecker.EnsureCanCreatePrivateRoomAsync(user.Id));
    }

    [Fact]
    public async Task GamificationService_ShouldIncrementStreakAndAwardFirstStepBadge()
    {
        await using var db = CreateInMemoryDb();
        var clock = new FakeDateTimeProvider();
        var user = new User { FullName = "Ayşe", Email = "ayse@test.com", PasswordHash = "hash", Role = UserRole.Student };
        db.Users.Add(user);
        db.Badges.Add(new Badge { Code = "FIRST_STEP", Name = "İlk Adım", Description = "Test", XpReward = 50 });
        await db.SaveChangesAsync();

        var service = new GamificationService(db, clock, NullLogger<GamificationService>.Instance);

        await service.RecordStudyActivityAsync(user.Id, 30, 20, 25);
        clock.UtcNow = clock.UtcNow.AddDays(1);
        await service.RecordStudyActivityAsync(user.Id, 45, 30, 30);

        var summary = await service.GetSummaryAsync(user.Id);
        Assert.Equal(2, summary.CurrentStreakDays);
        Assert.Equal(75, summary.TotalStudyMinutes);
        Assert.Equal(105, summary.TotalXp);
        Assert.Contains(summary.Badges, b => b.Code == "FIRST_STEP" && b.IsEarned);
    }

    [Fact]
    public async Task CoachingService_ShouldCreateStudyPlanAndNotification_WhenAssigningToActiveStudent()
    {
        await using var db = CreateInMemoryDb();
        var clock = new FakeDateTimeProvider();
        var coach = new User { FullName = "Koç Mehmet", Email = "koc@test.com", PasswordHash = "hash", Role = UserRole.Coach };
        var student = new User { FullName = "Öğrenci Zeynep", Email = "zeynep@test.com", PasswordHash = "hash", Role = UserRole.Student, InviteCode = "SP-ABC123" };
        db.Users.AddRange(coach, student);
        db.CoachStudentLinks.Add(new CoachStudentLink { CoachId = coach.Id, StudentId = student.Id, Status = LinkStatus.Active });
        await db.SaveChangesAsync();

        var notificationService = new NotificationService(db, clock);
        var coachingService = new CoachingService(db, new EntityAccessValidator(db), notificationService, clock, NullLogger<CoachingService>.Instance);

        var assigned = await coachingService.AssignTaskAsync(coach.Id, new CreateAssignedTaskRequest(
            student.Id, null, null, "40 Paragraf Çöz", "Süre tut", 40, 45, clock.UtcNow.AddDays(1)));

        Assert.Equal("[Koç Ödevi] 40 Paragraf Çöz", (await db.StudyPlanItems.FirstAsync()).Title);
        Assert.Single(await db.Notifications.ToListAsync());
        Assert.Equal(AssignmentStatus.Assigned, assigned.Status);
    }

    [Fact]
    public async Task EntityAccessValidator_ShouldThrowForbidden_WhenAccessingOtherUsersPrivateSubject()
    {
        await using var db = CreateInMemoryDb();
        var owner = new User { FullName = "Owner", Email = "o@test.com", PasswordHash = "h", Role = UserRole.Student };
        var intruder = new User { FullName = "Intruder", Email = "i@test.com", PasswordHash = "h", Role = UserRole.Student };
        var privateSubject = new StudyPulse.Domain.Entities.Curriculum.Subject
        {
            OwnerUserId = owner.Id,
            ExamType = ExamType.Yks,
            Name = "Özel Ders",
            IsSystemTemplate = false
        };
        db.Users.AddRange(owner, intruder);
        db.Subjects.Add(privateSubject);
        await db.SaveChangesAsync();

        var validator = new EntityAccessValidator(db);
        await Assert.ThrowsAsync<ForbiddenException>(() => validator.EnsureSubjectAccessibleAsync(intruder.Id, privateSubject.Id));
    }
}

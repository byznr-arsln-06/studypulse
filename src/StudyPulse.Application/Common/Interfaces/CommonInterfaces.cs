using Microsoft.EntityFrameworkCore;
using StudyPulse.Application.Common.Models;
using StudyPulse.Domain.Entities.Coaching;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Entities.Notes;
using StudyPulse.Domain.Entities.Planner;
using StudyPulse.Domain.Entities.Practice;
using StudyPulse.Domain.Entities.Rooms;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<ExamProfile> ExamProfiles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<CoachStudentLink> CoachStudentLinks { get; }
    DbSet<ParentStudentLink> ParentStudentLinks { get; }
    DbSet<AssignedTask> AssignedTasks { get; }
    DbSet<Subject> Subjects { get; }
    DbSet<Topic> Topics { get; }
    DbSet<UserTopicProgress> UserTopicProgresses { get; }
    DbSet<StudyPlanItem> StudyPlanItems { get; }
    DbSet<StudySession> StudySessions { get; }
    DbSet<StudyRoom> StudyRooms { get; }
    DbSet<StudyRoomParticipant> StudyRoomParticipants { get; }
    DbSet<StudyRoomMessage> StudyRoomMessages { get; }
    DbSet<StudyNote> StudyNotes { get; }
    DbSet<StudyResource> StudyResources { get; }
    DbSet<FileAttachment> FileAttachments { get; }
    DbSet<FlashcardDeck> FlashcardDecks { get; }
    DbSet<Flashcard> Flashcards { get; }
    DbSet<DailyPracticeLog> DailyPracticeLogs { get; }
    DbSet<MockExam> MockExams { get; }
    DbSet<MockExamSubjectResult> MockExamSubjectResults { get; }
    DbSet<MistakeEntry> MistakeEntries { get; }
    DbSet<UserStats> UserStats { get; }
    DbSet<Badge> Badges { get; }
    DbSet<UserBadge> UserBadges { get; }
    DbSet<Friendship> Friendships { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<AiUsageLog> AiUsageLogs { get; }
    DbSet<SubscriptionPlan> SubscriptionPlans { get; }
    DbSet<UserSubscription> UserSubscriptions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }
    Guid GetRequiredUserId();
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateOnly TodayUtc { get; }
}

public interface IFileStorageService
{
    Task<StoredFileResult> SaveAsync(Guid ownerUserId, FileUploadPayload file, CancellationToken cancellationToken = default);
    Task<(Stream Content, string ContentType, string FileName)> OpenReadAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid fileId, Guid requesterUserId, CancellationToken cancellationToken = default);
}

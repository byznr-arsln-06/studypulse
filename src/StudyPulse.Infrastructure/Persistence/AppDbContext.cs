using Microsoft.EntityFrameworkCore;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Domain.Entities.Coaching;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Entities.Notes;
using StudyPulse.Domain.Entities.Planner;
using StudyPulse.Domain.Entities.Practice;
using StudyPulse.Domain.Entities.Rooms;

namespace StudyPulse.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    protected AppDbContext(DbContextOptions options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<ExamProfile> ExamProfiles => Set<ExamProfile>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<CoachStudentLink> CoachStudentLinks => Set<CoachStudentLink>();
    public DbSet<ParentStudentLink> ParentStudentLinks => Set<ParentStudentLink>();
    public DbSet<AssignedTask> AssignedTasks => Set<AssignedTask>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<UserTopicProgress> UserTopicProgresses => Set<UserTopicProgress>();
    public DbSet<StudyPlanItem> StudyPlanItems => Set<StudyPlanItem>();
    public DbSet<StudySession> StudySessions => Set<StudySession>();
    public DbSet<StudyRoom> StudyRooms => Set<StudyRoom>();
    public DbSet<StudyRoomParticipant> StudyRoomParticipants => Set<StudyRoomParticipant>();
    public DbSet<StudyRoomMessage> StudyRoomMessages => Set<StudyRoomMessage>();
    public DbSet<StudyNote> StudyNotes => Set<StudyNote>();
    public DbSet<StudyResource> StudyResources => Set<StudyResource>();
    public DbSet<FileAttachment> FileAttachments => Set<FileAttachment>();
    public DbSet<FlashcardDeck> FlashcardDecks => Set<FlashcardDeck>();
    public DbSet<Flashcard> Flashcards => Set<Flashcard>();
    public DbSet<DailyPracticeLog> DailyPracticeLogs => Set<DailyPracticeLog>();
    public DbSet<MockExam> MockExams => Set<MockExam>();
    public DbSet<MockExamSubjectResult> MockExamSubjectResults => Set<MockExamSubjectResult>();
    public DbSet<MistakeEntry> MistakeEntries => Set<MistakeEntry>();
    public DbSet<UserStats> UserStats => Set<UserStats>();
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AiUsageLog> AiUsageLogs => Set<AiUsageLog>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<UserSubscription> UserSubscriptions => Set<UserSubscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyPulse.Domain.Entities.Coaching;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Entities.Notes;
using StudyPulse.Domain.Entities.Planner;
using StudyPulse.Domain.Entities.Practice;
using StudyPulse.Domain.Entities.Rooms;

namespace StudyPulse.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.InviteCode).HasMaxLength(20);

        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.InviteCode).IsUnique().HasFilter("[InviteCode] IS NOT NULL");

        builder.HasOne(x => x.ExamProfile)
            .WithOne(x => x.User)
            .HasForeignKey<ExamProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ExamProfileConfiguration : IEntityTypeConfiguration<ExamProfile>
{
    public void Configure(EntityTypeBuilder<ExamProfile> builder)
    {
        builder.Property(x => x.TargetNet).HasPrecision(8, 2);
        builder.Property(x => x.TargetScore).HasPrecision(8, 2);
        builder.Property(x => x.PreferredStudyStartTime).HasMaxLength(10).IsRequired();
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CoachingConfigurations :
    IEntityTypeConfiguration<CoachStudentLink>,
    IEntityTypeConfiguration<ParentStudentLink>,
    IEntityTypeConfiguration<AssignedTask>
{
    public void Configure(EntityTypeBuilder<CoachStudentLink> builder)
    {
        builder.HasIndex(x => new { x.CoachId, x.StudentId }).IsUnique();
        builder.HasOne(x => x.Coach).WithMany().HasForeignKey(x => x.CoachId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ParentStudentLink> builder)
    {
        builder.HasIndex(x => new { x.ParentId, x.StudentId }).IsUnique();
        builder.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<AssignedTask> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CoachNote).HasMaxLength(1000);
        builder.HasOne(x => x.Coach).WithMany().HasForeignKey(x => x.CoachId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class CurriculumConfigurations :
    IEntityTypeConfiguration<Subject>,
    IEntityTypeConfiguration<Topic>,
    IEntityTypeConfiguration<UserTopicProgress>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.ColorHex).HasMaxLength(20).IsRequired();
        builder.HasOne(x => x.OwnerUser).WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.HasOne(x => x.Subject).WithMany(s => s.Topics).HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.ParentTopic).WithMany().HasForeignKey(x => x.ParentTopicId).OnDelete(DeleteBehavior.NoAction);
    }

    public void Configure(EntityTypeBuilder<UserTopicProgress> builder)
    {
        builder.Property(x => x.PersonalSummary).HasMaxLength(2000);
        builder.HasIndex(x => new { x.UserId, x.TopicId }).IsUnique();
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class PlannerAndSessionConfigurations :
    IEntityTypeConfiguration<StudyPlanItem>,
    IEntityTypeConfiguration<StudySession>
{
    public void Configure(EntityTypeBuilder<StudyPlanItem> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.PlannedDate });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.AssignedTask).WithMany().HasForeignKey(x => x.AssignedTaskId).OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<StudySession> builder)
    {
        builder.Property(x => x.SessionNote).HasMaxLength(1000);
        builder.HasIndex(x => new { x.UserId, x.StartedAtUtc });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.StudyRoom).WithMany().HasForeignKey(x => x.StudyRoomId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class RoomConfigurations :
    IEntityTypeConfiguration<StudyRoom>,
    IEntityTypeConfiguration<StudyRoomParticipant>,
    IEntityTypeConfiguration<StudyRoomMessage>
{
    public void Configure(EntityTypeBuilder<StudyRoom> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.AccessCode).HasMaxLength(20);
        builder.HasOne(x => x.HostUser).WithMany().HasForeignKey(x => x.HostUserId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<StudyRoomParticipant> builder)
    {
        builder.Property(x => x.CurrentSubjectName).HasMaxLength(120);
        builder.HasIndex(x => new { x.StudyRoomId, x.UserId });
        builder.HasOne(x => x.StudyRoom).WithMany(r => r.Participants).HasForeignKey(x => x.StudyRoomId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<StudyRoomMessage> builder)
    {
        builder.Property(x => x.Content).HasMaxLength(1000).IsRequired();
        builder.HasOne(x => x.StudyRoom).WithMany().HasForeignKey(x => x.StudyRoomId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NotesAndPracticeConfigurations :
    IEntityTypeConfiguration<StudyNote>,
    IEntityTypeConfiguration<StudyResource>,
    IEntityTypeConfiguration<FileAttachment>,
    IEntityTypeConfiguration<FlashcardDeck>,
    IEntityTypeConfiguration<Flashcard>,
    IEntityTypeConfiguration<DailyPracticeLog>,
    IEntityTypeConfiguration<MockExam>,
    IEntityTypeConfiguration<MockExamSubjectResult>,
    IEntityTypeConfiguration<MistakeEntry>
{
    public void Configure(EntityTypeBuilder<StudyNote> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TagsCsv).HasMaxLength(500);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.NoAction);
    }

    public void Configure(EntityTypeBuilder<StudyResource> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.UrlOrLocation).HasMaxLength(500);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.NoAction);
    }

    public void Configure(EntityTypeBuilder<FileAttachment> builder)
    {
        builder.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.HasOne(x => x.OwnerUser).WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<FlashcardDeck> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.NoAction);
    }

    public void Configure(EntityTypeBuilder<Flashcard> builder)
    {
        builder.Property(x => x.FrontText).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.BackText).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => new { x.DeckId, x.NextReviewAtUtc });
        builder.HasOne(x => x.Deck).WithMany(d => d.Cards).HasForeignKey(x => x.DeckId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<DailyPracticeLog> builder)
    {
        builder.Property(x => x.NetScore).HasPrecision(8, 2);
        builder.Property(x => x.SourceName).HasMaxLength(150);
        builder.HasIndex(x => new { x.UserId, x.PracticeDate });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.NoAction);
    }

    public void Configure(EntityTypeBuilder<MockExam> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.PublisherName).HasMaxLength(120);
        builder.Property(x => x.TotalNet).HasPrecision(8, 2);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.UserId, x.ExamDate });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<MockExamSubjectResult> builder)
    {
        builder.Property(x => x.NetScore).HasPrecision(8, 2);
        builder.HasOne(x => x.MockExam).WithMany(m => m.SubjectResults).HasForeignKey(x => x.MockExamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MistakeEntry> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.AnalysisNote).HasMaxLength(2000);
        builder.Property(x => x.SourceName).HasMaxLength(150);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Topic).WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.MockExam).WithMany().HasForeignKey(x => x.MockExamId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(x => x.ImageFile).WithMany().HasForeignKey(x => x.ImageFileId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class EngagementAndBillingConfigurations :
    IEntityTypeConfiguration<UserStats>,
    IEntityTypeConfiguration<Badge>,
    IEntityTypeConfiguration<UserBadge>,
    IEntityTypeConfiguration<Friendship>,
    IEntityTypeConfiguration<Notification>,
    IEntityTypeConfiguration<AiUsageLog>,
    IEntityTypeConfiguration<SubscriptionPlan>,
    IEntityTypeConfiguration<UserSubscription>
{
    public void Configure(EntityTypeBuilder<UserStats> builder)
    {
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<Badge> builder)
    {
        builder.Property(x => x.Code).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }

    public void Configure(EntityTypeBuilder<UserBadge> builder)
    {
        builder.HasIndex(x => new { x.UserId, x.BadgeId }).IsUnique();
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Badge).WithMany().HasForeignKey(x => x.BadgeId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<Friendship> builder)
    {
        builder.HasIndex(x => new { x.RequesterId, x.AddresseeId }).IsUnique();
        builder.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Addressee).WithMany().HasForeignKey(x => x.AddresseeId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(500).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.IsRead });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<AiUsageLog> builder)
    {
        builder.Property(x => x.ActionType).HasMaxLength(80).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.CreatedAtUtc });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.MonthlyPriceTry).HasPrecision(8, 2);
        builder.HasIndex(x => x.Code).IsUnique();
    }

    public void Configure(EntityTypeBuilder<UserSubscription> builder)
    {
        builder.Property(x => x.ExternalPaymentReference).HasMaxLength(120);
        builder.HasIndex(x => new { x.UserId, x.Status });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.SubscriptionPlan).WithMany().HasForeignKey(x => x.SubscriptionPlanId).OnDelete(DeleteBehavior.Restrict);
    }
}

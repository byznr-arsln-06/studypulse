using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudyPulse.Infrastructure.Persistence.PostgresMigrations;

/// <inheritdoc />
public partial class _20261230185757_InitialPostgres : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Badges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                XpReward = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Badges", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SubscriptionPlans",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Code = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                MonthlyPriceTry = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                MaxPrivateRooms = table.Column<int>(type: "integer", nullable: false),
                DailyAiLimit = table.Column<int>(type: "integer", nullable: false),
                MaxStorageMb = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SubscriptionPlans", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FullName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PasswordHash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Role = table.Column<int>(type: "integer", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                TimeZoneId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                InviteCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AiUsageLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                ActionType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                PromptLength = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiUsageLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiUsageLogs_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CoachStudentLinks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CoachId = table.Column<Guid>(type: "uuid", nullable: false),
                StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CoachStudentLinks", x => x.Id);
                table.ForeignKey(
                    name: "FK_CoachStudentLinks_Users_CoachId",
                    column: x => x.CoachId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CoachStudentLinks_Users_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ExamProfiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                TargetExam = table.Column<int>(type: "integer", nullable: false),
                ScoreBranch = table.Column<int>(type: "integer", nullable: false),
                ExamDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                DailyStudyGoalMinutes = table.Column<int>(type: "integer", nullable: false),
                DailyQuestionGoal = table.Column<int>(type: "integer", nullable: false),
                TargetNet = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                TargetScore = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                PreferredStudyStartTime = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExamProfiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExamProfiles_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "FileAttachments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                StorageKey = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FileAttachments", x => x.Id);
                table.ForeignKey(
                    name: "FK_FileAttachments_Users_OwnerUserId",
                    column: x => x.OwnerUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Friendships",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RequesterId = table.Column<Guid>(type: "uuid", nullable: false),
                AddresseeId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Friendships", x => x.Id);
                table.ForeignKey(
                    name: "FK_Friendships_Users_AddresseeId",
                    column: x => x.AddresseeId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Friendships_Users_RequesterId",
                    column: x => x.RequesterId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MockExams",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                ExamType = table.Column<int>(type: "integer", nullable: false),
                ScoreBranch = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                PublisherName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                ExamDate = table.Column<DateOnly>(type: "date", nullable: false),
                DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                TotalCorrect = table.Column<int>(type: "integer", nullable: false),
                TotalWrong = table.Column<int>(type: "integer", nullable: false),
                TotalBlank = table.Column<int>(type: "integer", nullable: false),
                TotalNet = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MockExams", x => x.Id);
                table.ForeignKey(
                    name: "FK_MockExams_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<int>(type: "integer", nullable: false),
                Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                Message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                IsRead = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notifications_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ParentStudentLinks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ParentId = table.Column<Guid>(type: "uuid", nullable: false),
                StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ParentStudentLinks", x => x.Id);
                table.ForeignKey(
                    name: "FK_ParentStudentLinks_Users_ParentId",
                    column: x => x.ParentId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ParentStudentLinks_Users_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_RefreshTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudyRooms",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                HostUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ExamType = table.Column<int>(type: "integer", nullable: false),
                IsPrivate = table.Column<bool>(type: "boolean", nullable: false),
                AccessCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                MaxCapacity = table.Column<int>(type: "integer", nullable: false),
                PomodoroMinutes = table.Column<int>(type: "integer", nullable: false),
                BreakMinutes = table.Column<int>(type: "integer", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                TimerStartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsBreakPhase = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudyRooms", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudyRooms_Users_HostUserId",
                    column: x => x.HostUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Subjects",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                ExamType = table.Column<int>(type: "integer", nullable: false),
                ScoreBranch = table.Column<int>(type: "integer", nullable: true),
                Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                ColorHex = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                OrderIndex = table.Column<int>(type: "integer", nullable: false),
                IsSystemTemplate = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Subjects", x => x.Id);
                table.ForeignKey(
                    name: "FK_Subjects_Users_OwnerUserId",
                    column: x => x.OwnerUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UserBadges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                BadgeId = table.Column<Guid>(type: "uuid", nullable: false),
                EarnedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserBadges", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserBadges_Badges_BadgeId",
                    column: x => x.BadgeId,
                    principalTable: "Badges",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_UserBadges_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserStats",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                TotalXp = table.Column<int>(type: "integer", nullable: false),
                CurrentStreakDays = table.Column<int>(type: "integer", nullable: false),
                LongestStreakDays = table.Column<int>(type: "integer", nullable: false),
                LastStudyDate = table.Column<DateOnly>(type: "date", nullable: true),
                TotalStudyMinutes = table.Column<int>(type: "integer", nullable: false),
                TotalQuestionsSolved = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserStats", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserStats_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserSubscriptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SubscriptionPlanId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                StartsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ExternalPaymentReference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserSubscriptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserSubscriptions_SubscriptionPlans_SubscriptionPlanId",
                    column: x => x.SubscriptionPlanId,
                    principalTable: "SubscriptionPlans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserSubscriptions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudyRoomMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StudyRoomId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Content = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudyRoomMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudyRoomMessages_StudyRooms_StudyRoomId",
                    column: x => x.StudyRoomId,
                    principalTable: "StudyRooms",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StudyRoomMessages_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StudyRoomParticipants",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StudyRoomId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CurrentSubjectName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                JoinedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LeftAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudyRoomParticipants", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudyRoomParticipants_StudyRooms_StudyRoomId",
                    column: x => x.StudyRoomId,
                    principalTable: "StudyRooms",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StudyRoomParticipants_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MockExamSubjectResults",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                MockExamId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                CorrectCount = table.Column<int>(type: "integer", nullable: false),
                WrongCount = table.Column<int>(type: "integer", nullable: false),
                BlankCount = table.Column<int>(type: "integer", nullable: false),
                NetScore = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MockExamSubjectResults", x => x.Id);
                table.ForeignKey(
                    name: "FK_MockExamSubjectResults_MockExams_MockExamId",
                    column: x => x.MockExamId,
                    principalTable: "MockExams",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_MockExamSubjectResults_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StudyResources",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: true),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Type = table.Column<int>(type: "integer", nullable: false),
                UrlOrLocation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                TotalUnits = table.Column<int>(type: "integer", nullable: false),
                CompletedUnits = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudyResources", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudyResources_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StudyResources_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Topics",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                ParentTopicId = table.Column<Guid>(type: "uuid", nullable: true),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                OrderIndex = table.Column<int>(type: "integer", nullable: false),
                EstimatedMinutes = table.Column<int>(type: "integer", nullable: false),
                DifficultyLevel = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Topics", x => x.Id);
                table.ForeignKey(
                    name: "FK_Topics_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Topics_Topics_ParentTopicId",
                    column: x => x.ParentTopicId,
                    principalTable: "Topics",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "AssignedTasks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CoachId = table.Column<Guid>(type: "uuid", nullable: false),
                StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: true),
                TopicId = table.Column<Guid>(type: "uuid", nullable: true),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                CoachNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                TargetQuestionCount = table.Column<int>(type: "integer", nullable: true),
                TargetMinutes = table.Column<int>(type: "integer", nullable: true),
                DueDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssignedTasks", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssignedTasks_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_AssignedTasks_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_AssignedTasks_Users_CoachId",
                    column: x => x.CoachId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AssignedTasks_Users_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "DailyPracticeLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                TopicId = table.Column<Guid>(type: "uuid", nullable: true),
                PracticeDate = table.Column<DateOnly>(type: "date", nullable: false),
                CorrectCount = table.Column<int>(type: "integer", nullable: false),
                WrongCount = table.Column<int>(type: "integer", nullable: false),
                BlankCount = table.Column<int>(type: "integer", nullable: false),
                NetScore = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                SourceName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DailyPracticeLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_DailyPracticeLogs_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_DailyPracticeLogs_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_DailyPracticeLogs_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "FlashcardDecks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: true),
                TopicId = table.Column<Guid>(type: "uuid", nullable: true),
                Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FlashcardDecks", x => x.Id);
                table.ForeignKey(
                    name: "FK_FlashcardDecks_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_FlashcardDecks_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_FlashcardDecks_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MistakeEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                TopicId = table.Column<Guid>(type: "uuid", nullable: true),
                MockExamId = table.Column<Guid>(type: "uuid", nullable: true),
                ImageFileId = table.Column<Guid>(type: "uuid", nullable: true),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                AnalysisNote = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                SourceName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                ReviewCount = table.Column<int>(type: "integer", nullable: false),
                IsResolved = table.Column<bool>(type: "boolean", nullable: false),
                NextReviewAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MistakeEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_MistakeEntries_FileAttachments_ImageFileId",
                    column: x => x.ImageFileId,
                    principalTable: "FileAttachments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_MistakeEntries_MockExams_MockExamId",
                    column: x => x.MockExamId,
                    principalTable: "MockExams",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_MistakeEntries_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_MistakeEntries_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_MistakeEntries_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudyNotes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: true),
                TopicId = table.Column<Guid>(type: "uuid", nullable: true),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                MarkdownContent = table.Column<string>(type: "text", nullable: false),
                TagsCsv = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                IsPinned = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudyNotes", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudyNotes_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StudyNotes_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StudyNotes_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudySessions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: true),
                TopicId = table.Column<Guid>(type: "uuid", nullable: true),
                StudyRoomId = table.Column<Guid>(type: "uuid", nullable: true),
                Mode = table.Column<int>(type: "integer", nullable: false),
                StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                EndedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                NetStudyMinutes = table.Column<int>(type: "integer", nullable: false),
                BreakMinutes = table.Column<int>(type: "integer", nullable: false),
                FocusRating = table.Column<int>(type: "integer", nullable: true),
                SessionNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudySessions", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudySessions_StudyRooms_StudyRoomId",
                    column: x => x.StudyRoomId,
                    principalTable: "StudyRooms",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StudySessions_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StudySessions_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StudySessions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserTopicProgresses",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                TopicId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                ConfidenceScore = table.Column<int>(type: "integer", nullable: false),
                PersonalSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                LastStudiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserTopicProgresses", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserTopicProgresses_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_UserTopicProgresses_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StudyPlanItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: true),
                TopicId = table.Column<Guid>(type: "uuid", nullable: true),
                AssignedTaskId = table.Column<Guid>(type: "uuid", nullable: true),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                PlannedDate = table.Column<DateOnly>(type: "date", nullable: false),
                PlannedStartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                PlannedMinutes = table.Column<int>(type: "integer", nullable: false),
                IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                CarriedOverFromDate = table.Column<DateOnly>(type: "date", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudyPlanItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudyPlanItems_AssignedTasks_AssignedTaskId",
                    column: x => x.AssignedTaskId,
                    principalTable: "AssignedTasks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_StudyPlanItems_Subjects_SubjectId",
                    column: x => x.SubjectId,
                    principalTable: "Subjects",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StudyPlanItems_Topics_TopicId",
                    column: x => x.TopicId,
                    principalTable: "Topics",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StudyPlanItems_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Flashcards",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                DeckId = table.Column<Guid>(type: "uuid", nullable: false),
                FrontText = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                BackText = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                RepetitionCount = table.Column<int>(type: "integer", nullable: false),
                EaseFactor = table.Column<double>(type: "double precision", nullable: false),
                IntervalDays = table.Column<int>(type: "integer", nullable: false),
                NextReviewAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LastReviewedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Flashcards", x => x.Id);
                table.ForeignKey(
                    name: "FK_Flashcards_FlashcardDecks_DeckId",
                    column: x => x.DeckId,
                    principalTable: "FlashcardDecks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiUsageLogs_UserId_CreatedAtUtc",
            table: "AiUsageLogs",
            columns: new[] { "UserId", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_AssignedTasks_CoachId",
            table: "AssignedTasks",
            column: "CoachId");

        migrationBuilder.CreateIndex(
            name: "IX_AssignedTasks_StudentId",
            table: "AssignedTasks",
            column: "StudentId");

        migrationBuilder.CreateIndex(
            name: "IX_AssignedTasks_SubjectId",
            table: "AssignedTasks",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_AssignedTasks_TopicId",
            table: "AssignedTasks",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_Badges_Code",
            table: "Badges",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CoachStudentLinks_CoachId_StudentId",
            table: "CoachStudentLinks",
            columns: new[] { "CoachId", "StudentId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CoachStudentLinks_StudentId",
            table: "CoachStudentLinks",
            column: "StudentId");

        migrationBuilder.CreateIndex(
            name: "IX_DailyPracticeLogs_SubjectId",
            table: "DailyPracticeLogs",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_DailyPracticeLogs_TopicId",
            table: "DailyPracticeLogs",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_DailyPracticeLogs_UserId_PracticeDate",
            table: "DailyPracticeLogs",
            columns: new[] { "UserId", "PracticeDate" });

        migrationBuilder.CreateIndex(
            name: "IX_ExamProfiles_UserId",
            table: "ExamProfiles",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FileAttachments_OwnerUserId",
            table: "FileAttachments",
            column: "OwnerUserId");

        migrationBuilder.CreateIndex(
            name: "IX_FlashcardDecks_SubjectId",
            table: "FlashcardDecks",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_FlashcardDecks_TopicId",
            table: "FlashcardDecks",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_FlashcardDecks_UserId",
            table: "FlashcardDecks",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Flashcards_DeckId_NextReviewAtUtc",
            table: "Flashcards",
            columns: new[] { "DeckId", "NextReviewAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_Friendships_AddresseeId",
            table: "Friendships",
            column: "AddresseeId");

        migrationBuilder.CreateIndex(
            name: "IX_Friendships_RequesterId_AddresseeId",
            table: "Friendships",
            columns: new[] { "RequesterId", "AddresseeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MistakeEntries_ImageFileId",
            table: "MistakeEntries",
            column: "ImageFileId");

        migrationBuilder.CreateIndex(
            name: "IX_MistakeEntries_MockExamId",
            table: "MistakeEntries",
            column: "MockExamId");

        migrationBuilder.CreateIndex(
            name: "IX_MistakeEntries_SubjectId",
            table: "MistakeEntries",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_MistakeEntries_TopicId",
            table: "MistakeEntries",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_MistakeEntries_UserId",
            table: "MistakeEntries",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_MockExams_UserId_ExamDate",
            table: "MockExams",
            columns: new[] { "UserId", "ExamDate" });

        migrationBuilder.CreateIndex(
            name: "IX_MockExamSubjectResults_MockExamId",
            table: "MockExamSubjectResults",
            column: "MockExamId");

        migrationBuilder.CreateIndex(
            name: "IX_MockExamSubjectResults_SubjectId",
            table: "MockExamSubjectResults",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_UserId_IsRead",
            table: "Notifications",
            columns: new[] { "UserId", "IsRead" });

        migrationBuilder.CreateIndex(
            name: "IX_ParentStudentLinks_ParentId_StudentId",
            table: "ParentStudentLinks",
            columns: new[] { "ParentId", "StudentId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ParentStudentLinks_StudentId",
            table: "ParentStudentLinks",
            column: "StudentId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            table: "RefreshTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            table: "RefreshTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyNotes_SubjectId",
            table: "StudyNotes",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyNotes_TopicId",
            table: "StudyNotes",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyNotes_UserId",
            table: "StudyNotes",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyPlanItems_AssignedTaskId",
            table: "StudyPlanItems",
            column: "AssignedTaskId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyPlanItems_SubjectId",
            table: "StudyPlanItems",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyPlanItems_TopicId",
            table: "StudyPlanItems",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyPlanItems_UserId_PlannedDate",
            table: "StudyPlanItems",
            columns: new[] { "UserId", "PlannedDate" });

        migrationBuilder.CreateIndex(
            name: "IX_StudyResources_SubjectId",
            table: "StudyResources",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyResources_UserId",
            table: "StudyResources",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyRoomMessages_StudyRoomId",
            table: "StudyRoomMessages",
            column: "StudyRoomId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyRoomMessages_UserId",
            table: "StudyRoomMessages",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyRoomParticipants_StudyRoomId_UserId",
            table: "StudyRoomParticipants",
            columns: new[] { "StudyRoomId", "UserId" });

        migrationBuilder.CreateIndex(
            name: "IX_StudyRoomParticipants_UserId",
            table: "StudyRoomParticipants",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudyRooms_HostUserId",
            table: "StudyRooms",
            column: "HostUserId");

        migrationBuilder.CreateIndex(
            name: "IX_StudySessions_StudyRoomId",
            table: "StudySessions",
            column: "StudyRoomId");

        migrationBuilder.CreateIndex(
            name: "IX_StudySessions_SubjectId",
            table: "StudySessions",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_StudySessions_TopicId",
            table: "StudySessions",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_StudySessions_UserId_StartedAtUtc",
            table: "StudySessions",
            columns: new[] { "UserId", "StartedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_Subjects_OwnerUserId",
            table: "Subjects",
            column: "OwnerUserId");

        migrationBuilder.CreateIndex(
            name: "IX_SubscriptionPlans_Code",
            table: "SubscriptionPlans",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Topics_ParentTopicId",
            table: "Topics",
            column: "ParentTopicId");

        migrationBuilder.CreateIndex(
            name: "IX_Topics_SubjectId",
            table: "Topics",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_UserBadges_BadgeId",
            table: "UserBadges",
            column: "BadgeId");

        migrationBuilder.CreateIndex(
            name: "IX_UserBadges_UserId_BadgeId",
            table: "UserBadges",
            columns: new[] { "UserId", "BadgeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_InviteCode",
            table: "Users",
            column: "InviteCode",
            unique: true,
            filter: "\"InviteCode\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_UserStats_UserId",
            table: "UserStats",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserSubscriptions_SubscriptionPlanId",
            table: "UserSubscriptions",
            column: "SubscriptionPlanId");

        migrationBuilder.CreateIndex(
            name: "IX_UserSubscriptions_UserId_Status",
            table: "UserSubscriptions",
            columns: new[] { "UserId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_UserTopicProgresses_TopicId",
            table: "UserTopicProgresses",
            column: "TopicId");

        migrationBuilder.CreateIndex(
            name: "IX_UserTopicProgresses_UserId_TopicId",
            table: "UserTopicProgresses",
            columns: new[] { "UserId", "TopicId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AiUsageLogs");

        migrationBuilder.DropTable(
            name: "CoachStudentLinks");

        migrationBuilder.DropTable(
            name: "DailyPracticeLogs");

        migrationBuilder.DropTable(
            name: "ExamProfiles");

        migrationBuilder.DropTable(
            name: "Flashcards");

        migrationBuilder.DropTable(
            name: "Friendships");

        migrationBuilder.DropTable(
            name: "MistakeEntries");

        migrationBuilder.DropTable(
            name: "MockExamSubjectResults");

        migrationBuilder.DropTable(
            name: "Notifications");

        migrationBuilder.DropTable(
            name: "ParentStudentLinks");

        migrationBuilder.DropTable(
            name: "RefreshTokens");

        migrationBuilder.DropTable(
            name: "StudyNotes");

        migrationBuilder.DropTable(
            name: "StudyPlanItems");

        migrationBuilder.DropTable(
            name: "StudyResources");

        migrationBuilder.DropTable(
            name: "StudyRoomMessages");

        migrationBuilder.DropTable(
            name: "StudyRoomParticipants");

        migrationBuilder.DropTable(
            name: "StudySessions");

        migrationBuilder.DropTable(
            name: "UserBadges");

        migrationBuilder.DropTable(
            name: "UserStats");

        migrationBuilder.DropTable(
            name: "UserSubscriptions");

        migrationBuilder.DropTable(
            name: "UserTopicProgresses");

        migrationBuilder.DropTable(
            name: "FlashcardDecks");

        migrationBuilder.DropTable(
            name: "FileAttachments");

        migrationBuilder.DropTable(
            name: "MockExams");

        migrationBuilder.DropTable(
            name: "AssignedTasks");

        migrationBuilder.DropTable(
            name: "StudyRooms");

        migrationBuilder.DropTable(
            name: "Badges");

        migrationBuilder.DropTable(
            name: "SubscriptionPlans");

        migrationBuilder.DropTable(
            name: "Topics");

        migrationBuilder.DropTable(
            name: "Subjects");

        migrationBuilder.DropTable(
            name: "Users");
    }
}

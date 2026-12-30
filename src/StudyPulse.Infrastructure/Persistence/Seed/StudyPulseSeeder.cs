using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Modules.Identity.Interfaces;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Entities.Notes;
using StudyPulse.Domain.Entities.Planner;
using StudyPulse.Domain.Entities.Practice;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Infrastructure.Persistence.Seed;

public sealed class StudyPulseSeeder
{
    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IConfiguration _configuration;
    private readonly ILogger<StudyPulseSeeder> _logger;

    public StudyPulseSeeder(
        AppDbContext dbContext,
        IPasswordHasherService passwordHasher,
        IConfiguration configuration,
        ILogger<StudyPulseSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedSubscriptionPlansAsync(cancellationToken);
        await SeedBadgesAsync(cancellationToken);
        await SeedYksKpssCurriculumAsync(cancellationToken);
        await SeedConfiguredAdminAsync(cancellationToken);
        await SeedDemoStudentWithDataAsync(cancellationToken);
    }

    private async Task SeedSubscriptionPlansAsync(CancellationToken cancellationToken)
    {
        if (await _dbContext.SubscriptionPlans.AsNoTracking().AnyAsync(cancellationToken))
        {
            return;
        }

        _dbContext.SubscriptionPlans.AddRange(
            new SubscriptionPlan
            {
                Code = PlanCode.Free,
                Name = "Ücretsiz Temel Plan",
                MonthlyPriceTry = 0m,
                MaxPrivateRooms = 1,
                DailyAiLimit = 3,
                MaxStorageMb = 25
            },
            new SubscriptionPlan
            {
                Code = PlanCode.Pro,
                Name = "StudyPulse Pro",
                MonthlyPriceTry = 149.90m,
                MaxPrivateRooms = 10,
                DailyAiLimit = 50,
                MaxStorageMb = 500
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Abonelik planları başlangıç verisi eklendi.");
    }

    private async Task SeedBadgesAsync(CancellationToken cancellationToken)
    {
        if (await _dbContext.Badges.AsNoTracking().AnyAsync(cancellationToken))
        {
            return;
        }

        _dbContext.Badges.AddRange(
            new Badge { Code = "FIRST_STEP", Name = "İlk Adım", Description = "İlk çalışma oturumunu veya soru setini tamamla.", XpReward = 50 },
            new Badge { Code = "STREAK_7", Name = "7 Günlük Seri", Description = "7 gün kesintisiz ders çalış.", XpReward = 150 },
            new Badge { Code = "MARATHON_600", Name = "10 Saat Maratonu", Description = "Toplam 600 dakika odaklan.", XpReward = 250 },
            new Badge { Code = "SOLVER_500", Name = "500 Soru Avcısı", Description = "Toplam 500 soru çöz.", XpReward = 200 });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedYksKpssCurriculumAsync(CancellationToken cancellationToken)
    {
        if (await _dbContext.Subjects.AsNoTracking().AnyAsync(s => s.IsSystemTemplate, cancellationToken))
        {
            return;
        }

        var templates = BuildCurriculumTemplates();
        _dbContext.Subjects.AddRange(templates);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("YKS ve KPSS hazır müfredat şablonları ({Count} ders) eklendi.", templates.Count);
    }

    private async Task SeedConfiguredAdminAsync(CancellationToken cancellationToken)
    {
        var adminEmail = _configuration["SeedAdmin:Email"];
        var adminPassword = _configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        var normalized = adminEmail.Trim().ToLowerInvariant();
        if (await _dbContext.Users.AsNoTracking().AnyAsync(u => u.Email == normalized, cancellationToken))
        {
            return;
        }

        var admin = new User
        {
            FullName = _configuration["SeedAdmin:FullName"] ?? "StudyPulse Yönetici",
            Email = normalized,
            Role = UserRole.Admin,
            IsActive = true
        };
        admin.PasswordHash = _passwordHasher.HashPassword(admin, adminPassword);

        _dbContext.Users.Add(admin);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Yapılandırılmış admin hesabı oluşturuldu: {AdminId}", admin.Id);
    }

    private async Task SeedDemoStudentWithDataAsync(CancellationToken cancellationToken)
    {
        var demoEmail = _configuration["SeedDemo:StudentEmail"];
        var demoPassword = _configuration["SeedDemo:StudentPassword"];
        if (string.IsNullOrWhiteSpace(demoEmail) || string.IsNullOrWhiteSpace(demoPassword))
        {
            return;
        }

        var normalized = demoEmail.Trim().ToLowerInvariant();
        var student = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalized, cancellationToken);

        if (student is null)
        {
            student = new User
            {
                FullName = _configuration["SeedDemo:StudentFullName"] ?? "Ayşe Yılmaz",
                Email = normalized,
                Role = UserRole.Student,
                IsActive = true,
                InviteCode = "SP-DEMO01"
            };
            student.PasswordHash = _passwordHasher.HashPassword(student, demoPassword);
            _dbContext.Users.Add(student);

            var freePlan = await _dbContext.SubscriptionPlans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Code == PlanCode.Free, cancellationToken);

            if (freePlan is not null)
            {
                _dbContext.UserSubscriptions.Add(new UserSubscription
                {
                    UserId = student.Id,
                    SubscriptionPlanId = freePlan.Id,
                    Status = SubscriptionStatus.Active,
                    StartsAtUtc = DateTime.UtcNow
                });
            }

            _dbContext.ExamProfiles.Add(new ExamProfile
            {
                UserId = student.Id,
                TargetExam = ExamType.Yks,
                ScoreBranch = ScoreBranch.YksSay,
                ExamDateUtc = new DateTime(2027, 6, 20, 7, 15, 0, DateTimeKind.Utc),
                DailyStudyGoalMinutes = 240,
                DailyQuestionGoal = 120,
                TargetNet = 95.0m
            });

            _dbContext.UserStats.Add(new UserStats
            {
                UserId = student.Id,
                TotalXp = 180,
                CurrentStreakDays = 4,
                LongestStreakDays = 4,
                LastStudyDate = DateOnly.FromDateTime(DateTime.UtcNow),
                TotalStudyMinutes = 140,
                TotalQuestionsSolved = 75
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Demo öğrenci hesabı oluşturuldu: {StudentId}", student.Id);
        }

        if (await _dbContext.StudyPlanItems.AsNoTracking().AnyAsync(p => p.UserId == student.Id, cancellationToken))
        {
            return;
        }

        var subjects = await _dbContext.Subjects
            .AsNoTracking()
            .Include(s => s.Topics)
            .Where(s => s.IsSystemTemplate)
            .OrderBy(s => s.OrderIndex)
            .Take(2)
            .ToListAsync(cancellationToken);

        var turkce = subjects.FirstOrDefault();
        var matematik = subjects.Skip(1).FirstOrDefault() ?? turkce;
        if (turkce is null || matematik is null)
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var mathTopicId = matematik.Topics.FirstOrDefault()?.Id;
        var trTopicId = turkce.Topics.FirstOrDefault()?.Id;

        _dbContext.StudyPlanItems.AddRange(
            new StudyPlanItem
            {
                UserId = student.Id,
                SubjectId = matematik.Id,
                TopicId = mathTopicId,
                Title = "Problemler 40 Soru Çözümü",
                PlannedDate = today,
                PlannedStartTime = new TimeOnly(10, 0),
                PlannedMinutes = 60,
                IsCompleted = true
            },
            new StudyPlanItem
            {
                UserId = student.Id,
                SubjectId = turkce.Id,
                TopicId = trTopicId,
                Title = "Paragraf Hız Testi",
                PlannedDate = today,
                PlannedStartTime = new TimeOnly(14, 30),
                PlannedMinutes = 45,
                IsCompleted = false
            },
            new StudyPlanItem
            {
                UserId = student.Id,
                SubjectId = matematik.Id,
                Title = "Deneme Yanlışları Tekrarı",
                PlannedDate = today.AddDays(1),
                PlannedStartTime = new TimeOnly(16, 0),
                PlannedMinutes = 40,
                IsCompleted = false
            });

        _dbContext.StudySessions.AddRange(
            new StudySession
            {
                UserId = student.Id,
                SubjectId = matematik.Id,
                TopicId = mathTopicId,
                Mode = StudySessionMode.Pomodoro,
                StartedAtUtc = DateTime.UtcNow.AddHours(-5),
                EndedAtUtc = DateTime.UtcNow.AddHours(-4),
                NetStudyMinutes = 50,
                BreakMinutes = 10,
                FocusRating = 5,
                SessionNote = "Oran-orantı ve sayı problemleri tamamlandı."
            },
            new StudySession
            {
                UserId = student.Id,
                SubjectId = turkce.Id,
                TopicId = trTopicId,
                Mode = StudySessionMode.CustomTimer,
                StartedAtUtc = DateTime.UtcNow.AddDays(-1),
                EndedAtUtc = DateTime.UtcNow.AddDays(-1).AddMinutes(45),
                NetStudyMinutes = 45,
                BreakMinutes = 5,
                FocusRating = 4,
                SessionNote = "Paragraf ana düşünce testleri."
            });

        _dbContext.DailyPracticeLogs.Add(new DailyPracticeLog
        {
            UserId = student.Id,
            SubjectId = matematik.Id,
            TopicId = mathTopicId,
            PracticeDate = today,
            CorrectCount = 32,
            WrongCount = 4,
            BlankCount = 4,
            NetScore = 31.0m,
            SourceName = "345 TYT Matematik"
        });

        var mockExam = new MockExam
        {
            UserId = student.Id,
            ExamType = ExamType.Yks,
            ScoreBranch = ScoreBranch.YksTyt,
            Title = "TYT Genel Demo Denemesi #1",
            PublisherName = "StudyPulse Demo",
            ExamDate = today.AddDays(-2),
            DurationMinutes = 165,
            TotalCorrect = 61,
            TotalWrong = 8,
            TotalBlank = 11,
            TotalNet = 59.0m,
            Notes = "Süre yönetimi iyiydi, problem sorularına hız kazandırılacak."
        };
        mockExam.SubjectResults.Add(new MockExamSubjectResult
        {
            SubjectId = turkce.Id,
            CorrectCount = 31,
            WrongCount = 5,
            BlankCount = 4,
            NetScore = 29.75m
        });
        mockExam.SubjectResults.Add(new MockExamSubjectResult
        {
            SubjectId = matematik.Id,
            CorrectCount = 30,
            WrongCount = 3,
            BlankCount = 7,
            NetScore = 29.25m
        });
        _dbContext.MockExams.Add(mockExam);

        _dbContext.MistakeEntries.Add(new MistakeEntry
        {
            UserId = student.Id,
            SubjectId = matematik.Id,
            TopicId = mathTopicId,
            Title = "Hız Problemi — Ortalama Hız Formülü",
            AnalysisNote = "Gidiş-dönüş ortalama hızında aritmetik ortalama yerine harmonik ortalama kullanılmalı.",
            SourceName = "TYT Genel Demo Denemesi #1",
            ReviewCount = 1,
            IsResolved = false,
            NextReviewAtUtc = DateTime.UtcNow.AddDays(1)
        });

        var deck = new FlashcardDeck
        {
            UserId = student.Id,
            SubjectId = matematik.Id,
            Title = "TYT Matematik Kritik Formüller",
            Description = "Hızlı tekrar için temel problem ve üçgen kuralları."
        };
        deck.Cards.Add(new Flashcard
        {
            FrontText = "Ardışık n tam sayının toplam formülü nedir?",
            BackText = "n * (n + 1) / 2"
        });
        deck.Cards.Add(new Flashcard
        {
            FrontText = "Ortalama hız (eşit yolda gidiş V1, dönüş V2) nasıl hesaplanır?",
            BackText = "2 * V1 * V2 / (V1 + V2)"
        });
        _dbContext.FlashcardDecks.Add(deck);

        _dbContext.StudyNotes.Add(new StudyNote
        {
            UserId = student.Id,
            SubjectId = turkce.Id,
            Title = "Paragraf Soru Çözüm Stratejisi",
            MarkdownContent = "- Önce soru kökünü oku.\n- Olumsuz köklerde şıklardan eleme yap.\n- Her paragrafta anahtar kelimeleri işaretle.",
            TagsCsv = "turkce,paragraf,taktik",
            IsPinned = true
        });

        _dbContext.Notifications.Add(new Notification
        {
            UserId = student.Id,
            Type = NotificationType.System,
            Title = "StudyPulse'a Hoş Geldin",
            Message = "Demo çalışma planın ve deneme analizin hazırlandı.",
            IsRead = false
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Demo öğrenci başlangıç çalışma kayıtları oluşturuldu: {StudentId}", student.Id);
    }

    private static List<Subject> BuildCurriculumTemplates() =>
    [
        CreateTemplate(ExamType.Yks, ScoreBranch.YksTyt, "TYT Türkçe", "#DC2626", 1,
            ("Sözcükte ve Cümlede Anlam", 90, 2), ("Paragrafta Anlam", 180, 3), ("Ses Bilgisi ve Yazım-Noktalama", 120, 3), ("Cümlenin Ögeleri ve Fiilimsi", 120, 4)),
        CreateTemplate(ExamType.Yks, ScoreBranch.YksTyt, "TYT Matematik", "#2563EB", 2,
            ("Temel Kavramlar ve Sayı Basamakları", 150, 3), ("Problemler (Sayı-Kesir-Yüzde-Hız)", 240, 4), ("Fonksiyonlar ve Polinomlar", 180, 4), ("Üçgenler ve Geometri Temeli", 180, 4)),
        CreateTemplate(ExamType.Yks, ScoreBranch.YksTyt, "TYT Fen Bilimleri", "#059669", 3,
            ("Fizik: Hareket, Kuvvet ve Optik", 150, 4), ("Kimya: Atom, Periyodik Sistem ve Mol", 120, 3), ("Biyoloji: Hücre, Kalıtım ve Ekosistem", 120, 3)),
        CreateTemplate(ExamType.Yks, ScoreBranch.YksTyt, "TYT Sosyal Bilimler", "#D97706", 4,
            ("Tarih: İlk Çağ - Osmanlı - İnkılap", 150, 3), ("Coğrafya: Harita, İklim ve Nüfus", 120, 3), ("Felsefe ve Din Kültürü Temel Kavramlar", 90, 2)),
        CreateTemplate(ExamType.Yks, ScoreBranch.YksSay, "AYT Matematik", "#1D4ED8", 5,
            ("2. Dereceden Denklemler, Eşitsizlik, Parabol", 180, 4), ("Logaritma ve Diziler", 150, 4), ("Trigonometri", 210, 5), ("Limit, Türev ve İntegral", 300, 5)),
        CreateTemplate(ExamType.Yks, ScoreBranch.YksSay, "AYT Fizik-Kimya-Biyoloji", "#047857", 6,
            ("AYT Fizik: Elektrik, Manyetizma ve Modern Fizik", 210, 5), ("AYT Kimya: Denge, Elektrokimya ve Organik", 210, 4), ("AYT Biyoloji: Sistemler ve Genetik Şifre", 180, 4)),
        CreateTemplate(ExamType.Kpss, ScoreBranch.KpssGyGk, "KPSS Genel Yetenek - Türkçe", "#E11D48", 7,
            ("Sözel Mantık ve Akıl Yürütme", 150, 4), ("Paragraf ve Anlam Bilgisi", 150, 3), ("Dil Bilgisi Karma", 120, 3)),
        CreateTemplate(ExamType.Kpss, ScoreBranch.KpssGyGk, "KPSS Genel Yetenek - Matematik", "#4F46E5", 8,
            ("Sayısal Mantık ve Tablo-Grafik", 180, 4), ("Problemler (KPSS Standart)", 210, 4), ("Permütasyon, Kombinasyon, Olasılık", 150, 4)),
        CreateTemplate(ExamType.Kpss, ScoreBranch.KpssGyGk, "KPSS Genel Kültür - Tarih", "#B45309", 9,
            ("İslamiyet Öncesi ve İlk Türk-İslam Devletleri", 120, 3), ("Osmanlı Kültür, Medeniyet ve Dağılma", 180, 4), ("Kurtuluş Savaşı ve Atatürk İlkeleri", 180, 3)),
        CreateTemplate(ExamType.Kpss, ScoreBranch.KpssGyGk, "KPSS Genel Kültür - Coğrafya & Vatandaşlık", "#0D9488", 10,
            ("Türkiye Coğrafi Konumu, Yerşekilleri ve İklim", 150, 3), ("Türkiye Ekonomik Coğrafyası", 120, 3), ("Anayasa Hukuku ve İdare Hukuku", 150, 4)),
        CreateTemplate(ExamType.Kpss, ScoreBranch.KpssEgitim, "KPSS Eğitim Bilimleri", "#7C3AED", 11,
            ("Öğrenme Psikolojisi ve Gelişim Psikolojisi", 180, 3), ("Öğretim Yöntem ve Teknikleri (ÖYT)", 180, 3), ("Ölçme ve Değerlendirme", 150, 4), ("Rehberlik ve Program Geliştirme", 120, 3))
    ];

    private static Subject CreateTemplate(
        ExamType examType,
        ScoreBranch branch,
        string name,
        string colorHex,
        int orderIndex,
        params (string Name, int Minutes, int Difficulty)[] topics)
    {
        var subject = new Subject
        {
            OwnerUserId = null,
            ExamType = examType,
            ScoreBranch = branch,
            Name = name,
            ColorHex = colorHex,
            OrderIndex = orderIndex,
            IsSystemTemplate = true
        };

        for (var i = 0; i < topics.Length; i++)
        {
            subject.Topics.Add(new Topic
            {
                Name = topics[i].Name,
                EstimatedMinutes = topics[i].Minutes,
                DifficultyLevel = topics[i].Difficulty,
                OrderIndex = i + 1
            });
        }

        return subject;
    }
}

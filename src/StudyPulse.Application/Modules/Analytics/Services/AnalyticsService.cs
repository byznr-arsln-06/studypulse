using System.Text;
using Microsoft.EntityFrameworkCore;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Analytics.DTOs;
using StudyPulse.Application.Modules.Analytics.Interfaces;

namespace StudyPulse.Application.Modules.Analytics.Services;

public sealed class AnalyticsService : IAnalyticsService
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AnalyticsService(IAppDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<StudentDashboardAnalyticsDto> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var today = _dateTimeProvider.TodayUtc;
        var utcToday = _dateTimeProvider.UtcNow.Date;
        var trendStartDate = today.AddDays(-13);
        var trendStartUtc = utcToday.AddDays(-13);

        var profile = await _dbContext.ExamProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        var stats = await _dbContext.UserStats
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

        var sessions = await LoadSessionRowsAsync(userId, trendStartUtc, cancellationToken);
        var practiceLogs = await LoadPracticeRowsAsync(userId, trendStartDate, cancellationToken);

        var dueFlashcards = await _dbContext.Flashcards
            .AsNoTracking()
            .CountAsync(c => c.Deck.UserId == userId && c.NextReviewAtUtc <= _dateTimeProvider.UtcNow, cancellationToken);

        var unresolvedMistakes = await _dbContext.MistakeEntries
            .AsNoTracking()
            .CountAsync(m => m.UserId == userId && !m.IsResolved, cancellationToken);

        var mockTrend = await _dbContext.MockExams
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.ExamDate)
            .Take(20)
            .Select(m => new MockNetTrendDto(m.Id, m.Title, m.ExamDate, m.TotalNet))
            .ToListAsync(cancellationToken);

        var weakTopics = await GetWeakTopicsAsync(userId, cancellationToken);
        var trendList = BuildDailyTrends(trendStartDate, sessions, practiceLogs);
        var subjectDist = BuildSubjectDistribution(sessions, practiceLogs);

        int? daysUntilExam = profile?.ExamDateUtc.HasValue == true
            ? Math.Max(0, (profile.ExamDateUtc.Value.Date - utcToday).Days)
            : null;

        return new StudentDashboardAnalyticsDto(
            sessions.Where(s => s.Date == today).Sum(s => s.NetStudyMinutes),
            profile?.DailyStudyGoalMinutes ?? 240,
            practiceLogs.Where(p => p.PracticeDate == today).Sum(p => p.Total),
            profile?.DailyQuestionGoal ?? 150,
            stats?.CurrentStreakDays ?? 0,
            dueFlashcards,
            unresolvedMistakes,
            daysUntilExam,
            trendList,
            subjectDist,
            mockTrend,
            weakTopics);
    }

    public async Task<byte[]> ExportStudySummaryCsvAsync(Guid userId, int days = 30, CancellationToken cancellationToken = default)
    {
        var clampedDays = Math.Clamp(days, 1, 180);
        var startDate = _dateTimeProvider.TodayUtc.AddDays(-clampedDays + 1);
        var startUtc = _dateTimeProvider.UtcNow.Date.AddDays(-clampedDays + 1);

        var sessions = await _dbContext.StudySessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.StartedAtUtc >= startUtc)
            .Select(s => new { Date = DateOnly.FromDateTime(s.StartedAtUtc), s.NetStudyMinutes })
            .ToListAsync(cancellationToken);

        var practice = await _dbContext.DailyPracticeLogs
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.PracticeDate >= startDate)
            .Select(p => new { p.PracticeDate, Total = p.CorrectCount + p.WrongCount + p.BlankCount, p.NetScore })
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("Tarih,CalismaDakikasi,CozulenSoru,ToplamNet");

        for (var i = 0; i < clampedDays; i++)
        {
            var d = startDate.AddDays(i);
            var mins = sessions.Where(s => s.Date == d).Sum(s => s.NetStudyMinutes);
            var dayPractice = practice.Where(p => p.PracticeDate == d).ToList();
            var questions = dayPractice.Sum(p => p.Total);
            var net = dayPractice.Sum(p => p.NetScore);

            sb.AppendLine($"{d:yyyy-MM-dd},{mins},{questions},{net.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return [.. preamble, .. body];
    }

    private Task<List<SessionAggregateRow>> LoadSessionRowsAsync(Guid userId, DateTime trendStartUtc, CancellationToken cancellationToken) =>
        _dbContext.StudySessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.StartedAtUtc >= trendStartUtc)
            .Select(s => new SessionAggregateRow(
                s.SubjectId,
                s.Subject != null ? s.Subject.Name : "Genel",
                s.Subject != null ? s.Subject.ColorHex : "#64748B",
                DateOnly.FromDateTime(s.StartedAtUtc),
                s.NetStudyMinutes))
            .ToListAsync(cancellationToken);

    private Task<List<PracticeAggregateRow>> LoadPracticeRowsAsync(Guid userId, DateOnly trendStartDate, CancellationToken cancellationToken) =>
        _dbContext.DailyPracticeLogs
            .AsNoTracking()
            .Where(l => l.UserId == userId && l.PracticeDate >= trendStartDate)
            .Select(l => new PracticeAggregateRow(
                l.SubjectId,
                l.Subject.Name,
                l.Subject.ColorHex,
                l.PracticeDate,
                l.CorrectCount + l.WrongCount + l.BlankCount,
                l.NetScore))
            .ToListAsync(cancellationToken);

    private static IReadOnlyList<DailyStudyTrendDto> BuildDailyTrends(
        DateOnly startDate,
        IReadOnlyList<SessionAggregateRow> sessions,
        IReadOnlyList<PracticeAggregateRow> practiceLogs) =>
        Enumerable.Range(0, 14)
            .Select(offset => startDate.AddDays(offset))
            .Select(d => new DailyStudyTrendDto(
                d,
                sessions.Where(s => s.Date == d).Sum(s => s.NetStudyMinutes),
                practiceLogs.Where(p => p.PracticeDate == d).Sum(p => p.Total)))
            .ToList();

    private async Task<IReadOnlyList<WeakTopicAlertDto>> GetWeakTopicsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var lowConfidence = await _dbContext.UserTopicProgresses
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.ConfidenceScore <= 2)
            .Select(p => new
            {
                p.TopicId,
                SubjectName = p.Topic.Subject.Name,
                TopicName = p.Topic.Name,
                p.ConfidenceScore
            })
            .Take(10)
            .ToListAsync(cancellationToken);

        var topicIds = lowConfidence.Select(x => x.TopicId).ToList();
        var mistakeCounts = await _dbContext.MistakeEntries
            .AsNoTracking()
            .Where(m => m.UserId == userId && !m.IsResolved && m.TopicId.HasValue && topicIds.Contains(m.TopicId.Value))
            .GroupBy(m => m.TopicId!.Value)
            .Select(g => new { TopicId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TopicId, x => x.Count, cancellationToken);

        return lowConfidence
            .Select(x => new WeakTopicAlertDto(
                x.TopicId,
                x.SubjectName,
                x.TopicName,
                x.ConfidenceScore,
                mistakeCounts.GetValueOrDefault(x.TopicId, 0)))
            .OrderByDescending(x => x.UnresolvedMistakeCount)
            .ThenBy(x => x.ConfidenceScore)
            .Take(5)
            .ToList();
    }

    private static IReadOnlyList<SubjectDistributionDto> BuildSubjectDistribution(
        IReadOnlyList<SessionAggregateRow> sessions,
        IReadOnlyList<PracticeAggregateRow> practiceLogs)
    {
        var map = new Dictionary<Guid, SubjectAccumulator>();

        foreach (var s in sessions)
        {
            if (s.SubjectId.HasValue)
            {
                GetOrCreateAccumulator(map, s.SubjectId.Value, s.SubjectName, s.ColorHex).Minutes += s.NetStudyMinutes;
            }
        }

        foreach (var p in practiceLogs)
        {
            var entry = GetOrCreateAccumulator(map, p.SubjectId, p.SubjectName, p.ColorHex);
            entry.Questions += p.Total;
            entry.Nets.Add(p.NetScore);
        }

        return map.Select(kvp => new SubjectDistributionDto(
                kvp.Key,
                kvp.Value.Name,
                kvp.Value.Color,
                kvp.Value.Minutes,
                kvp.Value.Questions,
                kvp.Value.Nets.Count > 0 ? Math.Round(kvp.Value.Nets.Average(), 2) : 0m))
            .OrderByDescending(x => x.StudyMinutes + x.QuestionsSolved)
            .ToList();
    }

    private static SubjectAccumulator GetOrCreateAccumulator(
        Dictionary<Guid, SubjectAccumulator> map,
        Guid subjectId,
        string name,
        string color)
    {
        if (!map.TryGetValue(subjectId, out var acc))
        {
            acc = new SubjectAccumulator(name, color);
            map[subjectId] = acc;
        }

        return acc;
    }

    private sealed class SubjectAccumulator(string name, string color)
    {
        public string Name { get; } = name;
        public string Color { get; } = color;
        public int Minutes { get; set; }
        public int Questions { get; set; }
        public List<decimal> Nets { get; } = [];
    }

    private sealed record SessionAggregateRow(
        Guid? SubjectId,
        string SubjectName,
        string ColorHex,
        DateOnly Date,
        int NetStudyMinutes);

    private sealed record PracticeAggregateRow(
        Guid SubjectId,
        string SubjectName,
        string ColorHex,
        DateOnly PracticeDate,
        int Total,
        decimal NetScore);
}

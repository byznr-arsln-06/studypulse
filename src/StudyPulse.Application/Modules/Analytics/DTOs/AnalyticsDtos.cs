namespace StudyPulse.Application.Modules.Analytics.DTOs;

public sealed record DailyStudyTrendDto(
    DateOnly Date,
    int StudyMinutes,
    int QuestionsSolved);

public sealed record SubjectDistributionDto(
    Guid SubjectId,
    string SubjectName,
    string ColorHex,
    int StudyMinutes,
    int QuestionsSolved,
    decimal AverageNet);

public sealed record MockNetTrendDto(
    Guid MockExamId,
    string Title,
    DateOnly ExamDate,
    decimal TotalNet);

public sealed record WeakTopicAlertDto(
    Guid TopicId,
    string SubjectName,
    string TopicName,
    int ConfidenceScore,
    int UnresolvedMistakeCount);

public sealed record StudentDashboardAnalyticsDto(
    int TodayStudyMinutes,
    int DailyGoalMinutes,
    int TodayQuestionsSolved,
    int DailyQuestionGoal,
    int CurrentStreakDays,
    int DueFlashcardsCount,
    int UnresolvedMistakesCount,
    int? DaysUntilExam,
    IReadOnlyList<DailyStudyTrendDto> Last14DaysTrend,
    IReadOnlyList<SubjectDistributionDto> SubjectDistribution,
    IReadOnlyList<MockNetTrendDto> MockNetTrend,
    IReadOnlyList<WeakTopicAlertDto> WeakTopics);

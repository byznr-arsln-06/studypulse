namespace StudyPulse.Domain.Enums;

public enum UserRole
{
    Student = 1,
    Coach = 2,
    Parent = 3,
    Admin = 4
}

public enum ExamType
{
    Yks = 1,
    Kpss = 2
}

public enum ScoreBranch
{
    YksTyt = 1,
    YksSay = 2,
    YksEa = 3,
    YksSoz = 4,
    YksDil = 5,
    KpssGyGk = 6,
    KpssEgitim = 7,
    KpssOabt = 8,
    KpssAlan = 9
}

public enum LinkStatus
{
    Pending = 1,
    Active = 2,
    Revoked = 3
}

public enum TopicStatus
{
    NotStarted = 1,
    InProgress = 2,
    NeedsReview = 3,
    Completed = 4
}

public enum StudySessionMode
{
    Pomodoro = 1,
    CustomTimer = 2,
    Stopwatch = 3
}

public enum AssignmentStatus
{
    Assigned = 1,
    InProgress = 2,
    Completed = 3,
    Missed = 4
}

public enum ResourceType
{
    Book = 1,
    QuestionBank = 2,
    VideoPlaylist = 3,
    Pdf = 4,
    WebLink = 5
}

public enum RoomParticipantStatus
{
    Studying = 1,
    OnBreak = 2,
    Idle = 3
}

public enum FriendshipStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3
}

public enum NotificationType
{
    SessionReminder = 1,
    FlashcardDue = 2,
    MistakeReviewDue = 3,
    CoachAssignment = 4,
    StreakWarning = 5,
    ExamCountdown = 6,
    System = 7
}

public enum PlanCode
{
    Free = 1,
    Pro = 2
}

public enum SubscriptionStatus
{
    Active = 1,
    Cancelled = 2,
    Expired = 3
}

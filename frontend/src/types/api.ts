// Backend DomainEnums & Application Module DTO Sözleşmeleri

export type UserRole = 'Student' | 'Coach' | 'Parent' | 'Admin';

export type ExamType = 'Yks' | 'Kpss';

export type ScoreBranch =
  | 'YksTyt'
  | 'YksSay'
  | 'YksEa'
  | 'YksSoz'
  | 'YksDil'
  | 'KpssGyGk'
  | 'KpssEgitim'
  | 'KpssOabt'
  | 'KpssAlan';

export type LinkStatus = 'Pending' | 'Active' | 'Revoked';

export type TopicStatus = 'NotStarted' | 'InProgress' | 'NeedsReview' | 'Completed';

export type StudySessionMode = 'Pomodoro' | 'CustomTimer' | 'Stopwatch';

export type AssignmentStatus = 'Assigned' | 'InProgress' | 'Completed' | 'Missed';

export type ResourceType = 'Book' | 'QuestionBank' | 'VideoPlaylist' | 'Pdf' | 'WebLink';

export type RoomParticipantStatus = 'Studying' | 'OnBreak' | 'Idle';

export type FriendshipStatus = 'Pending' | 'Accepted' | 'Declined';

export type NotificationType =
  | 'SessionReminder'
  | 'FlashcardDue'
  | 'MistakeReviewDue'
  | 'CoachAssignment'
  | 'StreakWarning'
  | 'ExamCountdown'
  | 'System';

export type PlanCode = 'Free' | 'Pro';

export type SubscriptionStatus = 'Active' | 'Cancelled' | 'Expired';

// Identity DTOs
export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
  role: UserRole;
  targetExam: ExamType | null;
  scoreBranch: ScoreBranch | null;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

export interface AuthResponse {
  userId: string;
  fullName: string;
  email: string;
  role: UserRole;
  accessToken: string;
  refreshToken: string;
  expiresAtUtc: string;
  inviteCode: string | null;
}

export interface ExamProfileDto {
  targetExam: ExamType;
  scoreBranch: ScoreBranch;
  examDateUtc: string | null;
  dailyStudyGoalMinutes: number;
  dailyQuestionGoal: number;
  targetNet: number | null;
  targetScore: number | null;
  preferredStudyStartTime: string;
}

export interface ProfileDto {
  userId: string;
  fullName: string;
  email: string;
  role: UserRole;
  timeZoneId: string;
  inviteCode: string | null;
  examProfile: ExamProfileDto | null;
}

export interface UpdateProfileRequest {
  fullName: string;
  timeZoneId: string;
}

export interface UpdateExamProfileRequest {
  targetExam: ExamType;
  scoreBranch: ScoreBranch;
  examDateUtc: string | null;
  dailyStudyGoalMinutes: number;
  dailyQuestionGoal: number;
  targetNet: number | null;
  targetScore: number | null;
  preferredStudyStartTime: string;
}

// Curriculum DTOs
export interface TopicProgressItemDto {
  id: string;
  subjectId: string;
  parentTopicId: string | null;
  name: string;
  orderIndex: number;
  estimatedMinutes: number;
  difficultyLevel: number;
  status: TopicStatus;
  confidenceScore: number;
  personalSummary: string | null;
  lastStudiedAtUtc: string | null;
}

export interface SubjectDto {
  id: string;
  examType: ExamType;
  scoreBranch: ScoreBranch | null;
  name: string;
  colorHex: string;
  orderIndex: number;
  isSystemTemplate: boolean;
  topics: TopicProgressItemDto[];
}

export interface CreateSubjectRequest {
  examType: ExamType;
  scoreBranch: ScoreBranch | null;
  name: string;
  colorHex: string;
}

export interface CreateTopicRequest {
  subjectId: string;
  parentTopicId: string | null;
  name: string;
  estimatedMinutes: number;
  difficultyLevel: number;
}

export interface UpdateTopicProgressRequest {
  status: TopicStatus;
  confidenceScore: number;
  personalSummary: string | null;
}

// Planner & Sessions DTOs
export interface StudyPlanItemDto {
  id: string;
  subjectId: string | null;
  subjectName: string | null;
  subjectColorHex: string | null;
  topicId: string | null;
  topicName: string | null;
  assignedTaskId: string | null;
  title: string;
  plannedDate: string; // YYYY-MM-DD
  plannedStartTime: string | null; // HH:mm:ss
  plannedMinutes: number;
  isCompleted: boolean;
  carriedOverFromDate: string | null;
}

export interface CreatePlanItemRequest {
  subjectId: string | null;
  topicId: string | null;
  title: string;
  plannedDate: string;
  plannedStartTime: string | null;
  plannedMinutes: number;
}

export interface RescheduleUnfinishedRequest {
  fromDate: string;
  toDate: string;
}

export interface StudySessionDto {
  id: string;
  subjectId: string | null;
  subjectName: string | null;
  topicId: string | null;
  topicName: string | null;
  studyRoomId: string | null;
  mode: StudySessionMode;
  startedAtUtc: string;
  endedAtUtc: string | null;
  netStudyMinutes: number;
  breakMinutes: number;
  focusRating: number | null;
  sessionNote: string | null;
}

export interface StartSessionRequest {
  subjectId: string | null;
  topicId: string | null;
  studyRoomId: string | null;
  mode: StudySessionMode;
}

export interface CompleteSessionRequest {
  netStudyMinutes: number;
  breakMinutes: number;
  focusRating: number | null;
  sessionNote: string | null;
}

export interface LogManualSessionRequest {
  subjectId: string | null;
  topicId: string | null;
  mode: StudySessionMode;
  startedAtUtc: string;
  netStudyMinutes: number;
  breakMinutes: number;
  focusRating: number | null;
  sessionNote: string | null;
}

// Rooms DTOs
export interface StudyRoomParticipantDto {
  userId: string;
  fullName: string;
  status: RoomParticipantStatus;
  currentSubjectName: string | null;
  joinedAtUtc: string;
}

export interface StudyRoomDto {
  id: string;
  hostUserId: string;
  hostName: string;
  name: string;
  description: string | null;
  examType: ExamType;
  isPrivate: boolean;
  accessCode: string | null;
  maxCapacity: number;
  activeParticipantCount: number;
  pomodoroMinutes: number;
  breakMinutes: number;
  isActive: boolean;
  timerStartedAtUtc: string | null;
  isBreakPhase: boolean;
  participants: StudyRoomParticipantDto[];
}

export interface CreateStudyRoomRequest {
  name: string;
  description: string | null;
  examType: ExamType;
  isPrivate: boolean;
  maxCapacity: number;
  pomodoroMinutes: number;
  breakMinutes: number;
}

export interface JoinStudyRoomRequest {
  accessCode: string | null;
  currentSubjectName: string | null;
}

export interface StudyRoomMessageDto {
  id: string;
  studyRoomId: string;
  userId: string;
  senderName: string;
  content: string;
  sentAtUtc: string;
}

export interface SendRoomMessageRequest {
  content: string;
}

export interface UpdateRoomStatusRequest {
  status: RoomParticipantStatus;
  currentSubjectName: string | null;
}

export interface ControlRoomTimerRequest {
  start: boolean;
  isBreakPhase: boolean;
}

// Practice & Mistakes DTOs
export interface DailyPracticeLogDto {
  id: string;
  subjectId: string;
  subjectName: string;
  topicId: string | null;
  topicName: string | null;
  practiceDate: string;
  correctCount: number;
  wrongCount: number;
  blankCount: number;
  netScore: number;
  sourceName: string | null;
}

export interface LogDailyPracticeRequest {
  subjectId: string;
  topicId: string | null;
  practiceDate: string;
  correctCount: number;
  wrongCount: number;
  blankCount: number;
  sourceName: string | null;
}

export interface MockExamSubjectInput {
  subjectId: string;
  correctCount: number;
  wrongCount: number;
  blankCount: number;
}

export interface MockExamSubjectResultDto {
  subjectId: string;
  subjectName: string;
  correctCount: number;
  wrongCount: number;
  blankCount: number;
  netScore: number;
}

export interface CreateMockExamRequest {
  examType: ExamType;
  scoreBranch: ScoreBranch;
  title: string;
  publisherName: string | null;
  examDate: string;
  durationMinutes: number;
  notes: string | null;
  subjectResults: MockExamSubjectInput[];
}

export interface MockExamDto {
  id: string;
  examType: ExamType;
  scoreBranch: ScoreBranch;
  title: string;
  publisherName: string | null;
  examDate: string;
  durationMinutes: number;
  totalCorrect: number;
  totalWrong: number;
  totalBlank: number;
  totalNet: number;
  notes: string | null;
  subjectResults: MockExamSubjectResultDto[];
}

export interface MistakeEntryDto {
  id: string;
  subjectId: string;
  subjectName: string;
  topicId: string | null;
  topicName: string | null;
  mockExamId: string | null;
  imageFileId: string | null;
  title: string;
  analysisNote: string | null;
  sourceName: string | null;
  reviewCount: number;
  isResolved: boolean;
  nextReviewAtUtc: string;
}

// Flashcards DTOs
export interface FlashcardDeckDto {
  id: string;
  subjectId: string | null;
  subjectName: string | null;
  topicId: string | null;
  topicName: string | null;
  title: string;
  description: string | null;
  totalCards: number;
  dueTodayCount: number;
}

export interface CreateDeckRequest {
  subjectId: string | null;
  topicId: string | null;
  title: string;
  description: string | null;
}

export interface FlashcardDto {
  id: string;
  deckId: string;
  frontText: string;
  backText: string;
  repetitionCount: number;
  easeFactor: number;
  intervalDays: number;
  nextReviewAtUtc: string;
}

export interface CreateFlashcardRequest {
  frontText: string;
  backText: string;
}

export interface ReviewFlashcardRequest {
  quality: number;
}

// Notes & Resources DTOs
export interface StudyNoteDto {
  id: string;
  subjectId: string | null;
  subjectName: string | null;
  topicId: string | null;
  topicName: string | null;
  title: string;
  markdownContent: string;
  tags: string[];
  isPinned: boolean;
  updatedAtUtc: string;
}

export interface UpsertNoteRequest {
  subjectId: string | null;
  topicId: string | null;
  title: string;
  markdownContent: string;
  tags: string[] | null;
  isPinned: boolean;
}

export interface StudyResourceDto {
  id: string;
  subjectId: string | null;
  subjectName: string | null;
  title: string;
  type: ResourceType;
  urlOrLocation: string | null;
  totalUnits: number;
  completedUnits: number;
  completionPercent: number;
}

export interface UpsertResourceRequest {
  subjectId: string | null;
  title: string;
  type: ResourceType;
  urlOrLocation: string | null;
  totalUnits: number;
  completedUnits: number;
}

// Coaching & Parent DTOs
export interface LinkStudentRequest {
  studentInviteCode: string;
}

export interface LinkedStudentSummaryDto {
  linkId: string;
  studentId: string;
  studentName: string;
  studentEmail: string;
  targetExam: ExamType | null;
  scoreBranch: ScoreBranch | null;
  status: LinkStatus;
  currentStreakDays: number;
  last7DaysStudyMinutes: number;
  latestMockNet: number | null;
}

export interface PendingLinkRequestDto {
  linkId: string;
  requesterId: string;
  requesterName: string;
  requesterRole: string;
  requestedAtUtc: string;
}

export interface CreateAssignedTaskRequest {
  studentId: string;
  subjectId: string | null;
  topicId: string | null;
  title: string;
  coachNote: string | null;
  targetQuestionCount: number | null;
  targetMinutes: number | null;
  dueDateUtc: string;
}

export interface AssignedTaskDto {
  id: string;
  coachId: string;
  coachName: string;
  studentId: string;
  studentName: string;
  subjectId: string | null;
  subjectName: string | null;
  topicId: string | null;
  topicName: string | null;
  title: string;
  coachNote: string | null;
  targetQuestionCount: number | null;
  targetMinutes: number | null;
  dueDateUtc: string;
  status: AssignmentStatus;
  completedAtUtc: string | null;
}

export interface RecentMockSummaryDto {
  title: string;
  examDate: string;
  totalNet: number;
}

export interface ParentStudentOverviewDto {
  studentId: string;
  studentName: string;
  targetExam: ExamType | null;
  currentStreakDays: number;
  todayStudyMinutes: number;
  weeklyStudyMinutes: number;
  weeklyQuestionsSolved: number;
  completedAssignmentsCount: number;
  pendingAssignmentsCount: number;
  recentMocks: RecentMockSummaryDto[];
}

// Analytics DTOs
export interface DailyStudyTrendDto {
  date: string;
  studyMinutes: number;
  questionsSolved: number;
}

export interface SubjectDistributionDto {
  subjectId: string;
  subjectName: string;
  colorHex: string;
  studyMinutes: number;
  questionsSolved: number;
  averageNet: number;
}

export interface MockNetTrendDto {
  mockExamId: string;
  title: string;
  examDate: string;
  totalNet: number;
}

export interface WeakTopicAlertDto {
  topicId: string;
  subjectName: string;
  topicName: string;
  confidenceScore: number;
  unresolvedMistakeCount: number;
}

export interface StudentDashboardAnalyticsDto {
  todayStudyMinutes: number;
  dailyGoalMinutes: number;
  todayQuestionsSolved: number;
  dailyQuestionGoal: number;
  currentStreakDays: number;
  dueFlashcardsCount: number;
  unresolvedMistakesCount: number;
  daysUntilExam: number | null;
  last14DaysTrend: DailyStudyTrendDto[];
  subjectDistribution: SubjectDistributionDto[];
  mockNetTrend: MockNetTrendDto[];
  weakTopics: WeakTopicAlertDto[];
}

// Gamification & Social DTOs
export interface BadgeDto {
  id: string;
  code: string;
  name: string;
  description: string;
  xpReward: number;
  isEarned: boolean;
  earnedAtUtc: string | null;
}

export interface GamificationSummaryDto {
  totalXp: number;
  level: number;
  currentStreakDays: number;
  longestStreakDays: number;
  totalStudyMinutes: number;
  totalQuestionsSolved: number;
  badges: BadgeDto[];
}

export interface FriendDto {
  friendshipId: string;
  friendUserId: string;
  fullName: string;
  status: FriendshipStatus;
  currentStreakDays: number;
  totalXp: number;
}

export interface LeaderboardEntryDto {
  rank: number;
  userId: string;
  fullName: string;
  weeklyStudyMinutes: number;
  currentStreakDays: number;
  totalXp: number;
  isCurrentUser: boolean;
}

export interface SendFriendRequest {
  friendEmail: string;
}

// Notifications DTOs
export interface NotificationDto {
  id: string;
  type: NotificationType;
  title: string;
  message: string;
  isRead: boolean;
  createdAtUtc: string;
}

// AI Assistant DTOs
export interface SummarizeNoteRequest {
  title: string;
  content: string;
}

export interface GeneratedFlashcardSuggestionDto {
  frontText: string;
  backText: string;
}

export interface AiSummaryResponse {
  summaryMarkdown: string;
  keyTakeaways: string[];
  suggestedFlashcards: GeneratedFlashcardSuggestionDto[];
}

export interface StudyPlanSuggestionRequest {
  dailyMinutes: number;
  weakTopicNames: string[];
}

export interface SuggestedStudyBlockDto {
  topicName: string;
  recommendedMinutes: number;
  focusTip: string;
}

export interface AiStudyPlanSuggestionResponse {
  strategyNote: string;
  blocks: SuggestedStudyBlockDto[];
}

// Billing DTOs
export interface SubscriptionPlanDto {
  id: string;
  code: PlanCode;
  name: string;
  monthlyPriceTry: number;
  maxPrivateRooms: number;
  dailyAiLimit: number;
  maxStorageMb: number;
}

export interface CurrentSubscriptionDto {
  planCode: PlanCode;
  planName: string;
  status: SubscriptionStatus;
  startsAtUtc: string;
  endsAtUtc: string | null;
  maxPrivateRooms: number;
  dailyAiLimit: number;
  maxStorageMb: number;
  todayAiUsed: number;
  usedStorageBytes: number;
}

export interface UpgradeSubscriptionRequest {
  targetPlan: PlanCode;
  mockCardLast4: string | null;
}

// Admin DTOs
export interface AdminUserDto {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  activePlan: PlanCode;
  createdAtUtc: string;
}

export interface AdminSystemOverviewDto {
  totalUsers: number;
  activeStudents: number;
  activeCoaches: number;
  activeRoomsCount: number;
  proSubscribersCount: number;
  systemSubjectsCount: number;
}

export interface CreateTemplateSubjectRequest {
  examType: ExamType;
  scoreBranch: ScoreBranch | null;
  name: string;
  colorHex: string;
  orderIndex: number;
}

export interface CreateTemplateTopicRequest {
  subjectId: string;
  name: string;
  orderIndex: number;
  estimatedMinutes: number;
  difficultyLevel: number;
}

// RFC 7807 ProblemDetails
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
}

import { ApiError } from '@/lib/apiClient';
import type {
  AssignmentStatus,
  ExamType,
  FriendshipStatus,
  LinkStatus,
  NotificationType,
  PlanCode,
  ResourceType,
  RoomParticipantStatus,
  ScoreBranch,
  StudySessionMode,
  SubscriptionStatus,
  TopicStatus,
  UserRole,
} from '@/types/api';

export const USER_ROLE_LABELS: Record<UserRole, string> = {
  Student: 'Öğrenci',
  Coach: 'Koç / Öğretmen',
  Parent: 'Veli',
  Admin: 'Yönetici',
};

export const EXAM_TYPE_LABELS: Record<ExamType, string> = {
  Yks: 'YKS',
  Kpss: 'KPSS',
};

export const SCORE_BRANCH_LABELS: Record<ScoreBranch, string> = {
  YksTyt: 'YKS - TYT',
  YksSay: 'YKS - Sayısal (SAY)',
  YksEa: 'YKS - Eşit Ağırlık (EA)',
  YksSoz: 'YKS - Sözel (SÖZ)',
  YksDil: 'YKS - Yabancı Dil (DİL)',
  KpssGyGk: 'KPSS - Genel Yetenek & Genel Kültür',
  KpssEgitim: 'KPSS - Eğitim Bilimleri',
  KpssOabt: 'KPSS - ÖABT',
  KpssAlan: 'KPSS - Alan Bilgisi',
};

export const BRANCHES_BY_EXAM: Record<ExamType, ScoreBranch[]> = {
  Yks: ['YksTyt', 'YksSay', 'YksEa', 'YksSoz', 'YksDil'],
  Kpss: ['KpssGyGk', 'KpssEgitim', 'KpssOabt', 'KpssAlan'],
};

export const TOPIC_STATUS_LABELS: Record<TopicStatus, string> = {
  NotStarted: 'Başlanmadı',
  InProgress: 'Çalışılıyor',
  NeedsReview: 'Tekrar Gerekli',
  Completed: 'Tamamlandı',
};

export const TOPIC_STATUS_BADGE: Record<TopicStatus, string> = {
  NotStarted: 'text-bg-secondary',
  InProgress: 'text-bg-primary',
  NeedsReview: 'text-bg-warning',
  Completed: 'text-bg-success',
};

export const SESSION_MODE_LABELS: Record<StudySessionMode, string> = {
  Pomodoro: 'Pomodoro',
  CustomTimer: 'Özel Sayaç',
  Stopwatch: 'Kronometre',
};

export const ASSIGNMENT_STATUS_LABELS: Record<AssignmentStatus, string> = {
  Assigned: 'Atandı',
  InProgress: 'Devam Ediyor',
  Completed: 'Tamamlandı',
  Missed: 'Kaçırıldı',
};

export const ASSIGNMENT_STATUS_BADGE: Record<AssignmentStatus, string> = {
  Assigned: 'text-bg-secondary',
  InProgress: 'text-bg-primary',
  Completed: 'text-bg-success',
  Missed: 'text-bg-danger',
};

export const RESOURCE_TYPE_LABELS: Record<ResourceType, string> = {
  Book: 'Konu Kitabı',
  QuestionBank: 'Soru Bankası',
  VideoPlaylist: 'Video Oynatma Listesi',
  Pdf: 'PDF Doküman',
  WebLink: 'Web Bağlantısı',
};

export const ROOM_STATUS_LABELS: Record<RoomParticipantStatus, string> = {
  Studying: 'Çalışıyor',
  OnBreak: 'Molada',
  Idle: 'Beklemede',
};

export const ROOM_STATUS_BADGE: Record<RoomParticipantStatus, string> = {
  Studying: 'text-bg-success',
  OnBreak: 'text-bg-warning',
  Idle: 'text-bg-secondary',
};

export const LINK_STATUS_LABELS: Record<LinkStatus, string> = {
  Pending: 'Onay Bekliyor',
  Active: 'Aktif',
  Revoked: 'İptal Edildi',
};

export const FRIENDSHIP_STATUS_LABELS: Record<FriendshipStatus, string> = {
  Pending: 'Beklemede',
  Accepted: 'Arkadaş',
  Declined: 'Reddedildi',
};

export const NOTIFICATION_TYPE_LABELS: Record<NotificationType, string> = {
  SessionReminder: 'Oturum Hatırlatma',
  FlashcardDue: 'Bilgi Kartı Tekrarı',
  MistakeReviewDue: 'Hata Defteri Tekrarı',
  CoachAssignment: 'Koç Ödevi',
  StreakWarning: 'Seri Uyarısı',
  ExamCountdown: 'Sınav Geri Sayımı',
  System: 'Sistem',
};

export const PLAN_CODE_LABELS: Record<PlanCode, string> = {
  Free: 'Ücretsiz Plan',
  Pro: 'StudyPulse Pro',
};

export const SUBSCRIPTION_STATUS_LABELS: Record<SubscriptionStatus, string> = {
  Active: 'Aktif',
  Cancelled: 'İptal Edildi',
  Expired: 'Süresi Doldu',
};

export function getHomeRouteForRole(role: UserRole): string {
  switch (role) {
    case 'Coach':
      return '/coach';
    case 'Parent':
      return '/parent';
    case 'Admin':
      return '/admin';
    case 'Student':
    default:
      return '/dashboard';
  }
}

export function extractErrorMessage(err: unknown): string {
  if (err instanceof ApiError) {
    return err.message;
  }
  if (err instanceof Error && err.message) {
    return err.message;
  }
  return 'Beklenmeyen bir hata oluştu.';
}

export function formatMinutes(totalMinutes: number): string {
  const safe = Math.max(0, Math.round(totalMinutes));
  const hours = Math.floor(safe / 60);
  const mins = safe % 60;
  if (hours === 0) {
    return `${mins} dk`;
  }
  if (mins === 0) {
    return `${hours} sa`;
  }
  return `${hours} sa ${mins} dk`;
}

export function formatDateTr(dateStr: string | null | undefined): string {
  if (!dateStr) {
    return '-';
  }
  const date = new Date(dateStr);
  if (Number.isNaN(date.getTime())) {
    return dateStr;
  }
  return new Intl.DateTimeFormat('tr-TR', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  }).format(date);
}

export function formatDateTimeTr(dateStr: string | null | undefined): string {
  if (!dateStr) {
    return '-';
  }
  const date = new Date(dateStr);
  if (Number.isNaN(date.getTime())) {
    return dateStr;
  }
  return new Intl.DateTimeFormat('tr-TR', {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  }).format(date);
}

export function toDateOnlyInput(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function toTimeOnlyPayload(timeInput: string): string | null {
  const trimmed = timeInput.trim();
  if (!trimmed) {
    return null;
  }
  if (/^\d{2}:\d{2}$/.test(trimmed)) {
    return `${trimmed}:00`;
  }
  if (/^\d{2}:\d{2}:\d{2}$/.test(trimmed)) {
    return trimmed;
  }
  return null;
}

export function isSafeHttpUrl(url: string | null | undefined): boolean {
  if (!url) {
    return false;
  }
  try {
    const parsed = new URL(url);
    return parsed.protocol === 'http:' || parsed.protocol === 'https:';
  } catch {
    return false;
  }
}

export function getMondayOfWeek(baseDate: Date): Date {
  const copy = new Date(baseDate.getFullYear(), baseDate.getMonth(), baseDate.getDate());
  const day = copy.getDay();
  const diff = day === 0 ? -6 : 1 - day;
  copy.setDate(copy.getDate() + diff);
  return copy;
}

export function addDays(baseDate: Date, offset: number): Date {
  const copy = new Date(baseDate.getFullYear(), baseDate.getMonth(), baseDate.getDate());
  copy.setDate(copy.getDate() + offset);
  return copy;
}

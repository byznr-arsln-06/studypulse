using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Identity.DTOs;

public sealed record RegisterRequest(
    [Required(ErrorMessage = "Ad soyad zorunludur."), StringLength(150, MinimumLength = 2)] string FullName,
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz."), StringLength(200)] string Email,
    [Required(ErrorMessage = "Şifre zorunludur."), StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")] string Password,
    [EnumDataType(typeof(UserRole))] UserRole Role,
    ExamType? TargetExam,
    ScoreBranch? ScoreBranch);

public sealed record LoginRequest(
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress] string Email,
    [Required(ErrorMessage = "Şifre zorunludur.")] string Password);

public sealed record RefreshTokenRequest(
    [Required(ErrorMessage = "Yenileme anahtarı zorunludur.")] string RefreshToken);

public sealed record AuthResponse(
    Guid UserId,
    string FullName,
    string Email,
    UserRole Role,
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    string? InviteCode);

public sealed record ExamProfileDto(
    ExamType TargetExam,
    ScoreBranch ScoreBranch,
    DateTime? ExamDateUtc,
    int DailyStudyGoalMinutes,
    int DailyQuestionGoal,
    decimal? TargetNet,
    decimal? TargetScore,
    string PreferredStudyStartTime);

public sealed record ProfileDto(
    Guid UserId,
    string FullName,
    string Email,
    UserRole Role,
    string TimeZoneId,
    string? InviteCode,
    ExamProfileDto? ExamProfile);

public sealed record UpdateProfileRequest(
    [Required(ErrorMessage = "Ad soyad zorunludur."), StringLength(150, MinimumLength = 2)] string FullName,
    [Required, StringLength(100)] string TimeZoneId);

public sealed record UpdateExamProfileRequest(
    ExamType TargetExam,
    ScoreBranch ScoreBranch,
    DateTime? ExamDateUtc,
    [Range(15, 960)] int DailyStudyGoalMinutes,
    [Range(0, 2000)] int DailyQuestionGoal,
    [Range(0, 500)] decimal? TargetNet,
    [Range(0, 1000)] decimal? TargetScore,
    [Required, StringLength(10)] string PreferredStudyStartTime);

public sealed record InviteCodeResponse(string InviteCode);

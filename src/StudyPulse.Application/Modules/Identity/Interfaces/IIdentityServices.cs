using StudyPulse.Application.Modules.Identity.DTOs;
using StudyPulse.Domain.Entities.Identity;

namespace StudyPulse.Application.Modules.Identity.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync(Guid userId, string refreshToken, CancellationToken cancellationToken = default);
}

public interface IProfileService
{
    Task<ProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<ExamProfileDto> UpdateExamProfileAsync(Guid userId, UpdateExamProfileRequest request, CancellationToken cancellationToken = default);
    Task<string> RegenerateInviteCodeAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IPasswordHasherService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
}

public interface IJwtTokenService
{
    (string AccessToken, DateTime ExpiresAtUtc) GenerateAccessToken(User user);
    string GenerateRefreshToken();
    string HashToken(string rawToken);
}

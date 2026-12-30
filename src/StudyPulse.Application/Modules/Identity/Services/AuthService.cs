using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Identity.DTOs;
using StudyPulse.Application.Modules.Identity.Interfaces;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Entities.Identity;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Identity.Services;

public sealed class AuthService : IAuthService
{
    private readonly IAppDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IAppDbContext dbContext,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService,
        IDateTimeProvider dateTimeProvider,
        ILogger<AuthService> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRegisterRequest(request);
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var emailExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (emailExists)
        {
            throw new ConflictAppException("Bu e-posta adresi zaten kayıtlı.");
        }

        var user = CreateUserEntity(request, normalizedEmail);
        _dbContext.Users.Add(user);

        await InitializeStudentDefaultsAsync(user, request, cancellationToken);
        var authResponse = IssueTokens(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Yeni kullanıcı kaydedildi: {UserId}, Rol: {Role}", user.Id, user.Role);
        return authResponse;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ValidationAppException("E-posta ve şifre zorunludur.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null || !user.IsActive || !_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            throw new UnauthorizedAppException("Geçersiz e-posta veya şifre.");
        }

        var response = IssueTokens(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Kullanıcı giriş yaptı: {UserId}", user.Id);
        return response;
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ValidationAppException("Yenileme anahtarı zorunludur.");
        }

        var hashedToken = _jwtTokenService.HashToken(request.RefreshToken);
        var nowUtc = _dateTimeProvider.UtcNow;

        var storedToken = await _dbContext.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hashedToken, cancellationToken);

        if (storedToken is null || storedToken.RevokedAtUtc is not null || storedToken.ExpiresAtUtc <= nowUtc || !storedToken.User.IsActive)
        {
            throw new UnauthorizedAppException("Oturum yenileme anahtarı geçersiz veya süresi dolmuş.");
        }

        storedToken.RevokedAtUtc = nowUtc;
        var response = IssueTokens(storedToken.User);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return response;
    }

    public async Task LogoutAsync(Guid userId, string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var hashedToken = _jwtTokenService.HashToken(refreshToken);
        var storedToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.UserId == userId && t.TokenHash == hashedToken, cancellationToken);

        if (storedToken is null || storedToken.RevokedAtUtc is not null)
        {
            return;
        }

        storedToken.RevokedAtUtc = _dateTimeProvider.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Kullanıcı çıkış yaptı: {UserId}", userId);
    }

    private static void ValidateRegisterRequest(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length < 2)
        {
            throw new ValidationAppException("Ad soyad en az 2 karakter olmalıdır.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            throw new ValidationAppException("Geçerli bir e-posta adresi giriniz.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new ValidationAppException("Şifre en az 6 karakter olmalıdır.");
        }

        if (!Enum.IsDefined(request.Role))
        {
            throw new ValidationAppException("Geçersiz hesap rolü seçildi.");
        }

        if (request.Role == UserRole.Admin)
        {
            throw new ForbiddenException("Admin rolü ile herkese açık kayıt yapılamaz.");
        }
    }

    private User CreateUserEntity(RegisterRequest request, string normalizedEmail)
    {
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            Role = request.Role,
            IsActive = true,
            InviteCode = request.Role == UserRole.Student ? CodeGenerator.GenerateCode(6, "SP-") : null
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        return user;
    }

    private async Task InitializeStudentDefaultsAsync(User user, RegisterRequest request, CancellationToken cancellationToken)
    {
        var freePlan = await _dbContext.SubscriptionPlans
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == PlanCode.Free, cancellationToken);

        if (freePlan is not null)
        {
            _dbContext.UserSubscriptions.Add(new UserSubscription
            {
                UserId = user.Id,
                SubscriptionPlanId = freePlan.Id,
                Status = SubscriptionStatus.Active,
                StartsAtUtc = _dateTimeProvider.UtcNow
            });
        }

        if (user.Role != UserRole.Student)
        {
            return;
        }

        var targetExam = request.TargetExam ?? ExamType.Yks;
        var defaultBranch = request.ScoreBranch ?? (targetExam == ExamType.Yks ? ScoreBranch.YksSay : ScoreBranch.KpssGyGk);

        _dbContext.ExamProfiles.Add(new ExamProfile
        {
            UserId = user.Id,
            TargetExam = targetExam,
            ScoreBranch = defaultBranch
        });

        _dbContext.UserStats.Add(new UserStats
        {
            UserId = user.Id
        });
    }

    private AuthResponse IssueTokens(User user)
    {
        var (accessToken, expiresAtUtc) = _jwtTokenService.GenerateAccessToken(user);
        var rawRefreshToken = _jwtTokenService.GenerateRefreshToken();

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _jwtTokenService.HashToken(rawRefreshToken),
            ExpiresAtUtc = _dateTimeProvider.UtcNow.AddDays(14)
        });

        return new AuthResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            accessToken,
            rawRefreshToken,
            expiresAtUtc,
            user.InviteCode);
    }
}

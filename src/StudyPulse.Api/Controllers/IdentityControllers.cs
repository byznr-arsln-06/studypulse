using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Identity.DTOs;
using StudyPulse.Application.Modules.Identity.Interfaces;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUser;

    public AuthController(IAuthService authService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> RegisterAsync([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> LoginAsync([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> RefreshAsync([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> LogoutAsync([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        await _authService.LogoutAsync(_currentUser.GetRequiredUserId(), request.RefreshToken, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;
    private readonly ICurrentUserService _currentUser;

    public ProfileController(IProfileService profileService, ICurrentUserService currentUser)
    {
        _profileService = profileService;
        _currentUser = currentUser;
    }

    [HttpGet("me")]
    public async Task<ActionResult<ProfileDto>> GetMeAsync(CancellationToken cancellationToken) =>
        Ok(await _profileService.GetMyProfileAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPut("me")]
    public async Task<ActionResult<ProfileDto>> UpdateProfileAsync([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken) =>
        Ok(await _profileService.UpdateProfileAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPut("exam")]
    public async Task<ActionResult<ExamProfileDto>> UpdateExamProfileAsync([FromBody] UpdateExamProfileRequest request, CancellationToken cancellationToken) =>
        Ok(await _profileService.UpdateExamProfileAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPost("invite-code/regenerate")]
    public async Task<ActionResult<InviteCodeResponse>> RegenerateInviteCodeAsync(CancellationToken cancellationToken)
    {
        var code = await _profileService.RegenerateInviteCodeAsync(_currentUser.GetRequiredUserId(), cancellationToken);
        return Ok(new InviteCodeResponse(code));
    }
}

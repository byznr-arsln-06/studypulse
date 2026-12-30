using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Common.Models;
using StudyPulse.Application.Modules.Practice.DTOs;
using StudyPulse.Application.Modules.Practice.Interfaces;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PracticeController : ControllerBase
{
    private readonly IPracticeService _practiceService;
    private readonly ICurrentUserService _currentUser;

    public PracticeController(IPracticeService practiceService, ICurrentUserService currentUser)
    {
        _practiceService = practiceService;
        _currentUser = currentUser;
    }

    [HttpGet("daily")]
    public async Task<ActionResult<IReadOnlyList<DailyPracticeLogDto>>> GetDailyLogsAsync(
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default) =>
        Ok(await _practiceService.GetDailyLogsAsync(_currentUser.GetRequiredUserId(), days, cancellationToken));

    [HttpPost("daily")]
    public async Task<ActionResult<DailyPracticeLogDto>> LogDailyAsync(
        [FromBody] LogDailyPracticeRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _practiceService.LogDailyPracticeAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpGet("mocks")]
    public async Task<ActionResult<IReadOnlyList<MockExamDto>>> GetMockExamsAsync(CancellationToken cancellationToken) =>
        Ok(await _practiceService.GetMockExamsAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPost("mocks")]
    public async Task<ActionResult<MockExamDto>> CreateMockExamAsync(
        [FromBody] CreateMockExamRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _practiceService.CreateMockExamAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpDelete("mocks/{mockExamId:guid}")]
    public async Task<IActionResult> DeleteMockExamAsync(Guid mockExamId, CancellationToken cancellationToken)
    {
        await _practiceService.DeleteMockExamAsync(_currentUser.GetRequiredUserId(), mockExamId, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class MistakesController : ControllerBase
{
    private readonly IMistakeLogService _mistakeLogService;
    private readonly ICurrentUserService _currentUser;

    public MistakesController(
        IMistakeLogService mistakeLogService,
        ICurrentUserService currentUser)
    {
        _mistakeLogService = mistakeLogService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MistakeEntryDto>>> GetAllAsync(
        [FromQuery] Guid? subjectId,
        [FromQuery] bool? unresolvedOnly,
        CancellationToken cancellationToken) =>
        Ok(await _mistakeLogService.GetMistakesAsync(_currentUser.GetRequiredUserId(), subjectId, unresolvedOnly, cancellationToken));

    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<MistakeEntryDto>> CreateAsync(
        [FromForm] CreateMistakeFormRequest form,
        CancellationToken cancellationToken)
    {
        var request = new CreateMistakeRequest(
            form.SubjectId,
            form.TopicId,
            form.MockExamId,
            form.Title,
            form.AnalysisNote,
            form.SourceName);

        if (form.Image is null)
        {
            return Ok(await _mistakeLogService.CreateMistakeAsync(_currentUser.GetRequiredUserId(), request, null, cancellationToken));
        }

        await using var stream = form.Image.OpenReadStream();
        var payload = new FileUploadPayload(form.Image.FileName, form.Image.ContentType, form.Image.Length, stream);
        return Ok(await _mistakeLogService.CreateMistakeAsync(_currentUser.GetRequiredUserId(), request, payload, cancellationToken));
    }

    [HttpPost("{mistakeId:guid}/review")]
    public async Task<ActionResult<MistakeEntryDto>> MarkReviewedAsync(
        Guid mistakeId,
        [FromBody] ReviewMistakeRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _mistakeLogService.MarkReviewedAsync(_currentUser.GetRequiredUserId(), mistakeId, request.Resolved, cancellationToken));

    [HttpGet("files/{fileId:guid}")]
    public async Task<IActionResult> DownloadFileAsync(Guid fileId, CancellationToken cancellationToken)
    {
        var (stream, contentType, fileName) = await _mistakeLogService.OpenMistakeImageAsync(fileId, _currentUser.GetRequiredUserId(), cancellationToken);
        return File(stream, contentType, fileName);
    }

    [HttpDelete("{mistakeId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid mistakeId, CancellationToken cancellationToken)
    {
        await _mistakeLogService.DeleteMistakeAsync(_currentUser.GetRequiredUserId(), mistakeId, cancellationToken);
        return NoContent();
    }

    public sealed record CreateMistakeFormRequest
    {
        [Required]
        public Guid SubjectId { get; init; }
        public Guid? TopicId { get; init; }
        public Guid? MockExamId { get; init; }
        [Required(ErrorMessage = "Hata başlığı zorunludur."), StringLength(200, MinimumLength = 2)]
        public string Title { get; init; } = string.Empty;
        [StringLength(2000)]
        public string? AnalysisNote { get; init; }
        [StringLength(150)]
        public string? SourceName { get; init; }
        public IFormFile? Image { get; init; }
    }

    public sealed record ReviewMistakeRequest(bool Resolved);
}

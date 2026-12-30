using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Notes.DTOs;
using StudyPulse.Application.Modules.Notes.Interfaces;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class NotesController : ControllerBase
{
    private readonly INoteService _noteService;
    private readonly ICurrentUserService _currentUser;

    public NotesController(INoteService noteService, ICurrentUserService currentUser)
    {
        _noteService = noteService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudyNoteDto>>> GetAllAsync(
        [FromQuery] Guid? subjectId,
        [FromQuery] string? search,
        CancellationToken cancellationToken) =>
        Ok(await _noteService.GetNotesAsync(_currentUser.GetRequiredUserId(), subjectId, search, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<StudyNoteDto>> CreateAsync([FromBody] UpsertNoteRequest request, CancellationToken cancellationToken) =>
        Ok(await _noteService.CreateNoteAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPut("{noteId:guid}")]
    public async Task<ActionResult<StudyNoteDto>> UpdateAsync(Guid noteId, [FromBody] UpsertNoteRequest request, CancellationToken cancellationToken) =>
        Ok(await _noteService.UpdateNoteAsync(_currentUser.GetRequiredUserId(), noteId, request, cancellationToken));

    [HttpDelete("{noteId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid noteId, CancellationToken cancellationToken)
    {
        await _noteService.DeleteNoteAsync(_currentUser.GetRequiredUserId(), noteId, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ResourcesController : ControllerBase
{
    private readonly IResourceService _resourceService;
    private readonly ICurrentUserService _currentUser;

    public ResourcesController(IResourceService resourceService, ICurrentUserService currentUser)
    {
        _resourceService = resourceService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudyResourceDto>>> GetAllAsync(
        [FromQuery] Guid? subjectId,
        CancellationToken cancellationToken) =>
        Ok(await _resourceService.GetResourcesAsync(_currentUser.GetRequiredUserId(), subjectId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<StudyResourceDto>> CreateAsync([FromBody] UpsertResourceRequest request, CancellationToken cancellationToken) =>
        Ok(await _resourceService.CreateResourceAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpPatch("{resourceId:guid}/progress")]
    public async Task<ActionResult<StudyResourceDto>> UpdateProgressAsync(
        Guid resourceId,
        [FromBody] UpdateResourceProgressRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _resourceService.UpdateProgressAsync(_currentUser.GetRequiredUserId(), resourceId, request.CompletedUnits, cancellationToken));

    [HttpDelete("{resourceId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid resourceId, CancellationToken cancellationToken)
    {
        await _resourceService.DeleteResourceAsync(_currentUser.GetRequiredUserId(), resourceId, cancellationToken);
        return NoContent();
    }

    public sealed record UpdateResourceProgressRequest([Range(0, 50000)] int CompletedUnits);
}

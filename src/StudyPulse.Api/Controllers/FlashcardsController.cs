using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Flashcards.DTOs;
using StudyPulse.Application.Modules.Flashcards.Interfaces;

namespace StudyPulse.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class FlashcardsController : ControllerBase
{
    private readonly IFlashcardService _flashcardService;
    private readonly ICurrentUserService _currentUser;

    public FlashcardsController(IFlashcardService flashcardService, ICurrentUserService currentUser)
    {
        _flashcardService = flashcardService;
        _currentUser = currentUser;
    }

    [HttpGet("decks")]
    public async Task<ActionResult<IReadOnlyList<FlashcardDeckDto>>> GetDecksAsync(CancellationToken cancellationToken) =>
        Ok(await _flashcardService.GetDecksAsync(_currentUser.GetRequiredUserId(), cancellationToken));

    [HttpPost("decks")]
    public async Task<ActionResult<FlashcardDeckDto>> CreateDeckAsync([FromBody] CreateDeckRequest request, CancellationToken cancellationToken) =>
        Ok(await _flashcardService.CreateDeckAsync(_currentUser.GetRequiredUserId(), request, cancellationToken));

    [HttpGet("decks/{deckId:guid}/cards")]
    public async Task<ActionResult<IReadOnlyList<FlashcardDto>>> GetDeckCardsAsync(
        Guid deckId,
        [FromQuery] bool dueOnly = false,
        CancellationToken cancellationToken = default) =>
        Ok(await _flashcardService.GetDeckCardsAsync(_currentUser.GetRequiredUserId(), deckId, dueOnly, cancellationToken));

    [HttpPost("decks/{deckId:guid}/cards")]
    public async Task<ActionResult<FlashcardDto>> AddCardAsync(
        Guid deckId,
        [FromBody] CreateFlashcardRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _flashcardService.AddCardAsync(_currentUser.GetRequiredUserId(), deckId, request, cancellationToken));

    [HttpPost("cards/{cardId:guid}/review")]
    public async Task<ActionResult<FlashcardDto>> ReviewCardAsync(
        Guid cardId,
        [FromBody] ReviewFlashcardRequest request,
        CancellationToken cancellationToken) =>
        Ok(await _flashcardService.ReviewCardAsync(_currentUser.GetRequiredUserId(), cardId, request, cancellationToken));

    [HttpDelete("cards/{cardId:guid}")]
    public async Task<IActionResult> DeleteCardAsync(Guid cardId, CancellationToken cancellationToken)
    {
        await _flashcardService.DeleteCardAsync(_currentUser.GetRequiredUserId(), cardId, cancellationToken);
        return NoContent();
    }
}

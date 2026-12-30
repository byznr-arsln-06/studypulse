using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Flashcards.DTOs;
using StudyPulse.Application.Modules.Flashcards.Interfaces;
using StudyPulse.Domain.Entities.Practice;

namespace StudyPulse.Application.Modules.Flashcards.Services;

public sealed class SpacedRepetitionAlgorithm : ISpacedRepetitionAlgorithm
{
    public Sm2ReviewResult CalculateNextReview(
        int quality,
        int currentRepetition,
        double currentEaseFactor,
        int currentIntervalDays,
        DateTime utcNow)
    {
        if (quality is < 0 or > 5)
        {
            throw new ValidationAppException("Tekrar kalite puanı 0 ile 5 arasında olmalıdır.");
        }

        var nextEaseFactor = currentEaseFactor + (0.1 - (5 - quality) * (0.08 + (5 - quality) * 0.02));
        if (nextEaseFactor < 1.3)
        {
            nextEaseFactor = 1.3;
        }

        if (quality < 3)
        {
            return new Sm2ReviewResult(0, Math.Round(nextEaseFactor, 2), 1, utcNow.AddDays(1));
        }

        var nextRepetition = currentRepetition + 1;
        var nextInterval = nextRepetition switch
        {
            1 => 1,
            2 => 6,
            _ => Math.Max(1, (int)Math.Round(currentIntervalDays * nextEaseFactor))
        };

        return new Sm2ReviewResult(
            nextRepetition,
            Math.Round(nextEaseFactor, 2),
            nextInterval,
            utcNow.AddDays(nextInterval));
    }
}

public sealed class FlashcardService : IFlashcardService
{
    private readonly IAppDbContext _dbContext;
    private readonly IEntityAccessValidator _accessValidator;
    private readonly ISpacedRepetitionAlgorithm _sm2;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<FlashcardService> _logger;

    public FlashcardService(
        IAppDbContext dbContext,
        IEntityAccessValidator accessValidator,
        ISpacedRepetitionAlgorithm sm2,
        IDateTimeProvider dateTimeProvider,
        ILogger<FlashcardService> logger)
    {
        _dbContext = dbContext;
        _accessValidator = accessValidator;
        _sm2 = sm2;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<FlashcardDeckDto>> GetDecksAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var now = _dateTimeProvider.UtcNow;

        return await _dbContext.FlashcardDecks
            .AsNoTracking()
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Select(d => new FlashcardDeckDto(
                d.Id,
                d.SubjectId,
                d.Subject != null ? d.Subject.Name : null,
                d.TopicId,
                d.Topic != null ? d.Topic.Name : null,
                d.Title,
                d.Description,
                d.Cards.Count,
                d.Cards.Count(c => c.NextReviewAtUtc <= now)))
            .ToListAsync(cancellationToken);
    }

    public async Task<FlashcardDeckDto> CreateDeckAsync(Guid userId, CreateDeckRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ValidationAppException("Deste başlığı zorunludur.");
        }

        await _accessValidator.EnsureSubjectAccessibleAsync(userId, request.SubjectId, cancellationToken);
        await _accessValidator.EnsureTopicAccessibleAsync(userId, request.TopicId, request.SubjectId, cancellationToken);

        var deck = new FlashcardDeck
        {
            UserId = userId,
            SubjectId = request.SubjectId,
            TopicId = request.TopicId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim()
        };

        _dbContext.FlashcardDecks.Add(deck);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Bilgi kartı destesi oluşturuldu: {DeckId}, Kullanıcı: {UserId}", deck.Id, userId);

        var now = _dateTimeProvider.UtcNow;
        return await _dbContext.FlashcardDecks
            .AsNoTracking()
            .Where(d => d.Id == deck.Id)
            .Select(d => new FlashcardDeckDto(
                d.Id,
                d.SubjectId,
                d.Subject != null ? d.Subject.Name : null,
                d.TopicId,
                d.Topic != null ? d.Topic.Name : null,
                d.Title,
                d.Description,
                0,
                d.Cards.Count(c => c.NextReviewAtUtc <= now)))
            .FirstAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FlashcardDto>> GetDeckCardsAsync(
        Guid userId,
        Guid deckId,
        bool dueOnly,
        CancellationToken cancellationToken = default)
    {
        var ownsDeck = await _dbContext.FlashcardDecks
            .AsNoTracking()
            .AnyAsync(d => d.Id == deckId && d.UserId == userId, cancellationToken);

        if (!ownsDeck)
        {
            throw new NotFoundException("Bilgi kartı destesi bulunamadı.");
        }

        var query = _dbContext.Flashcards
            .AsNoTracking()
            .Where(c => c.DeckId == deckId);

        if (dueOnly)
        {
            var now = _dateTimeProvider.UtcNow;
            query = query.Where(c => c.NextReviewAtUtc <= now);
        }

        return await query
            .OrderBy(c => c.NextReviewAtUtc)
            .Select(c => new FlashcardDto(
                c.Id,
                c.DeckId,
                c.FrontText,
                c.BackText,
                c.RepetitionCount,
                c.EaseFactor,
                c.IntervalDays,
                c.NextReviewAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<FlashcardDto> AddCardAsync(
        Guid userId,
        Guid deckId,
        CreateFlashcardRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FrontText) || string.IsNullOrWhiteSpace(request.BackText))
        {
            throw new ValidationAppException("Kartın ön ve arka yüzü boş bırakılamaz.");
        }

        var ownsDeck = await _dbContext.FlashcardDecks
            .AsNoTracking()
            .AnyAsync(d => d.Id == deckId && d.UserId == userId, cancellationToken);

        if (!ownsDeck)
        {
            throw new NotFoundException("Bilgi kartı destesi bulunamadı.");
        }

        var card = new Flashcard
        {
            DeckId = deckId,
            FrontText = request.FrontText.Trim(),
            BackText = request.BackText.Trim(),
            NextReviewAtUtc = _dateTimeProvider.UtcNow
        };

        _dbContext.Flashcards.Add(card);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapCard(card);
    }

    public async Task<FlashcardDto> ReviewCardAsync(
        Guid userId,
        Guid cardId,
        ReviewFlashcardRequest request,
        CancellationToken cancellationToken = default)
    {
        var card = await _dbContext.Flashcards
            .Include(c => c.Deck)
            .FirstOrDefaultAsync(c => c.Id == cardId && c.Deck.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Bilgi kartı bulunamadı.");

        var now = _dateTimeProvider.UtcNow;
        var sm2Result = _sm2.CalculateNextReview(
            request.Quality,
            card.RepetitionCount,
            card.EaseFactor,
            card.IntervalDays,
            now);

        card.RepetitionCount = sm2Result.RepetitionCount;
        card.EaseFactor = sm2Result.EaseFactor;
        card.IntervalDays = sm2Result.IntervalDays;
        card.NextReviewAtUtc = sm2Result.NextReviewAtUtc;
        card.LastReviewedAtUtc = now;
        card.UpdatedAtUtc = now;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapCard(card);
    }

    public async Task DeleteCardAsync(Guid userId, Guid cardId, CancellationToken cancellationToken = default)
    {
        var card = await _dbContext.Flashcards
            .Include(c => c.Deck)
            .FirstOrDefaultAsync(c => c.Id == cardId && c.Deck.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Bilgi kartı bulunamadı.");

        _dbContext.Flashcards.Remove(card);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static FlashcardDto MapCard(Flashcard card) =>
        new(
            card.Id,
            card.DeckId,
            card.FrontText,
            card.BackText,
            card.RepetitionCount,
            card.EaseFactor,
            card.IntervalDays,
            card.NextReviewAtUtc);
}

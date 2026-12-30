using StudyPulse.Application.Modules.Flashcards.DTOs;

namespace StudyPulse.Application.Modules.Flashcards.Interfaces;

public interface IFlashcardService
{
    Task<IReadOnlyList<FlashcardDeckDto>> GetDecksAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<FlashcardDeckDto> CreateDeckAsync(Guid userId, CreateDeckRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FlashcardDto>> GetDeckCardsAsync(Guid userId, Guid deckId, bool dueOnly, CancellationToken cancellationToken = default);
    Task<FlashcardDto> AddCardAsync(Guid userId, Guid deckId, CreateFlashcardRequest request, CancellationToken cancellationToken = default);
    Task<FlashcardDto> ReviewCardAsync(Guid userId, Guid cardId, ReviewFlashcardRequest request, CancellationToken cancellationToken = default);
    Task DeleteCardAsync(Guid userId, Guid cardId, CancellationToken cancellationToken = default);
}

public interface ISpacedRepetitionAlgorithm
{
    Sm2ReviewResult CalculateNextReview(
        int quality,
        int currentRepetition,
        double currentEaseFactor,
        int currentIntervalDays,
        DateTime utcNow);
}

using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Modules.Flashcards.Services;

namespace StudyPulse.UnitTests;

public sealed class SpacedRepetitionAlgorithmTests
{
    private readonly SpacedRepetitionAlgorithm _sm2 = new();

    [Fact]
    public void CalculateNextReview_ShouldSet1DayThen6Days_OnSuccessfulReviews()
    {
        var now = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

        var first = _sm2.CalculateNextReview(quality: 4, currentRepetition: 0, currentEaseFactor: 2.5, currentIntervalDays: 0, now);
        Assert.Equal(1, first.RepetitionCount);
        Assert.Equal(1, first.IntervalDays);
        Assert.Equal(now.AddDays(1), first.NextReviewAtUtc);

        var second = _sm2.CalculateNextReview(quality: 5, first.RepetitionCount, first.EaseFactor, first.IntervalDays, now);
        Assert.Equal(2, second.RepetitionCount);
        Assert.Equal(6, second.IntervalDays);
        Assert.Equal(now.AddDays(6), second.NextReviewAtUtc);
    }

    [Fact]
    public void CalculateNextReview_ShouldResetRepetitionToZero_WhenQualityBelowThree()
    {
        var now = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);
        var result = _sm2.CalculateNextReview(quality: 2, currentRepetition: 4, currentEaseFactor: 2.4, currentIntervalDays: 18, now);

        Assert.Equal(0, result.RepetitionCount);
        Assert.Equal(1, result.IntervalDays);
        Assert.Equal(now.AddDays(1), result.NextReviewAtUtc);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void CalculateNextReview_ShouldThrow_WhenQualityOutOfRange(int quality)
    {
        var now = DateTime.UtcNow;
        Assert.Throws<ValidationAppException>(() => _sm2.CalculateNextReview(quality, 0, 2.5, 0, now));
    }
}

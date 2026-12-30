using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.AiAssistant.DTOs;
using StudyPulse.Application.Modules.AiAssistant.Interfaces;
using StudyPulse.Application.Modules.Billing.DTOs;
using StudyPulse.Application.Modules.Billing.Interfaces;
using StudyPulse.Domain.Entities.Engagement;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Infrastructure.Integrations;

/// <summary>
/// Test/Mock AI çalışma asistanı. Harici LLM anahtarı bağlandığında IAiService üzerinden değiştirilebilir.
/// </summary>
public sealed class MockAiService : IAiService
{
    private readonly IAppDbContext _dbContext;
    private readonly IQuotaChecker _quotaChecker;
    private readonly ILogger<MockAiService> _logger;

    public MockAiService(
        IAppDbContext dbContext,
        IQuotaChecker quotaChecker,
        ILogger<MockAiService> logger)
    {
        _dbContext = dbContext;
        _quotaChecker = quotaChecker;
        _logger = logger;
    }

    public async Task<AiSummaryResponse> SummarizeAndGenerateCardsAsync(
        Guid userId,
        SummarizeNoteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
        {
            throw new ValidationAppException("Özetlenecek not içeriği boş olamaz.");
        }

        await _quotaChecker.EnsureCanUseAiAsync(userId, cancellationToken);

        _dbContext.AiUsageLogs.Add(new AiUsageLog
        {
            UserId = userId,
            ActionType = "SummarizeNote",
            PromptLength = request.Content.Length
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        var title = string.IsNullOrWhiteSpace(request.Title) ? "Çalışma Notu" : request.Title.Trim();
        var sentences = request.Content
            .Split(['.', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(3)
            .ToList();

        if (sentences.Count == 0)
        {
            sentences.Add(request.Content.Trim());
        }

        var takeaways = sentences.Select((s, i) => $"{i + 1}. {s}").ToList();
        var cards = sentences.Select((s, i) => new GeneratedFlashcardSuggestionDto(
            $"{title} — Kritik Kavram #{i + 1} nedir?",
            s)).ToList();

        var bulletList = string.Join("\n", takeaways.Select(t => $"- {t}"));
        _logger.LogInformation("Mock AI not özeti üretildi: {UserId}", userId);
        return new AiSummaryResponse(
            $"### {title} — Yapay Zeka Özeti (Mock Mod)\n\n{bulletList}",
            takeaways,
            cards);
    }

    public async Task<AiStudyPlanSuggestionResponse> SuggestWeeklyPlanAsync(
        Guid userId,
        StudyPlanSuggestionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.DailyMinutes is < 30 or > 720)
        {
            throw new ValidationAppException("Günlük çalışma süresi 30 ile 720 dakika arasında olmalıdır.");
        }

        await _quotaChecker.EnsureCanUseAiAsync(userId, cancellationToken);

        _dbContext.AiUsageLogs.Add(new AiUsageLog
        {
            UserId = userId,
            ActionType = "SuggestPlan",
            PromptLength = request.WeakTopicNames.Count
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        var topics = request.WeakTopicNames.Count > 0
            ? request.WeakTopicNames
            : ["Paragraf / Anlam Bilgisi", "Problemler", "Genel Deneme Analizi"];

        var blockMinutes = Math.Max(30, request.DailyMinutes / Math.Max(1, topics.Count));
        var blocks = topics.Select((topic, index) => new SuggestedStudyBlockDto(
            topic,
            blockMinutes,
            index == 0
                ? "Önce 15 dk konu tekrarı, ardından zaman tutarak 25 soru çöz."
                : "Yanlış çıkan soruları mutlaka Hata Defterine kaydet.")).ToList();

        _logger.LogInformation("Mock AI haftalık plan önerisi üretildi: {UserId}", userId);
        return new AiStudyPlanSuggestionResponse(
            $"Günlük {request.DailyMinutes} dakikalık hedefiniz zayıf konulara ağırlık verecek şekilde dengelendi (Mock AI).",
            blocks);
    }
}

/// <summary>
/// Test/Mock ödeme sağlayıcısı. iyzico veya Stripe entegrasyonuna hazır IPaymentService sözleşmesi.
/// </summary>
public sealed class MockPaymentService : IPaymentService
{
    private readonly ILogger<MockPaymentService> _logger;

    public MockPaymentService(ILogger<MockPaymentService> logger)
    {
        _logger = logger;
    }

    public Task<PaymentCheckoutResult> ChargeSubscriptionAsync(
        Guid userId,
        PlanCode targetPlan,
        decimal amountTry,
        string? mockCardLast4,
        CancellationToken cancellationToken = default)
    {
        if (string.Equals(mockCardLast4, "0000", StringComparison.Ordinal))
        {
            return Task.FromResult(new PaymentCheckoutResult(false, string.Empty, "Test kartı reddedildi (0000)."));
        }

        var txRef = $"MOCK-TRX-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
        _logger.LogInformation("Mock ödeme onaylandı: {UserId}, Plan: {Plan}, Ref: {TxRef}", userId, targetPlan, txRef);

        return Task.FromResult(new PaymentCheckoutResult(true, txRef, "Mock ödeme başarıyla tamamlandı."));
    }
}

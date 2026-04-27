using PaymentPlatform.Api.Common;
using PaymentPlatform.Api.Exchange;

namespace PaymentPlatform.Api.Cards;

public record CardBalanceResult(
    Guid CardId,
    string Name,
    decimal CreditLimitUsd,
    decimal AvailableBalanceUsd,
    string Currency,
    decimal ExchangeRate,
    decimal AvailableBalanceConverted);

public class CardService
{
    private readonly CardRepository _cardRepository;
    private readonly ExchangeRateService _exchangeRateService;
    private readonly ILogger<CardService> _logger;

    public CardService(CardRepository cardRepository, ExchangeRateService exchangeRateService, ILogger<CardService> logger)
    {
        _cardRepository = cardRepository;
        _exchangeRateService = exchangeRateService;
        _logger = logger;
    }

    public async Task<Result<Card>> CreateAsync(string name, decimal creditLimit, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result<Card>.Failure("Name is required.");

        if (creditLimit <= 0)
            return Result<Card>.Failure("Credit limit must be greater than zero.");

        var card = new Card
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreditLimit = creditLimit,
            CreatedAt = DateTime.UtcNow
        };

        await _cardRepository.CreateAsync(card, ct);
        _logger.LogInformation("Card created successfully with ID: {CardId}", card.Id);
        return Result<Card>.Success(card);
    }

    public async Task<Result<CardBalanceResult>> GetBalanceAsync(Guid cardId, string? currency, CancellationToken ct = default)
    {
        if (CurrencyHelper.IsNullOrEmpty(currency))
            return Result<CardBalanceResult>.Failure("Currency is required.");

        var card = await _cardRepository.GetByIdAsync(cardId, ct);
        if (card == null)
            return Result<CardBalanceResult>.Failure($"Card {cardId} not found.");

        var usedAmount = card.Transactions.Sum(t => t.AmountUsd);
        var availableBalance = card.CreditLimit - usedAmount;

        if (string.Equals(currency!.Trim(), "USD", StringComparison.OrdinalIgnoreCase))
        {
            return Result<CardBalanceResult>.Success(new CardBalanceResult(
                CardId: card.Id,
                Name: card.Name,
                CreditLimitUsd: card.CreditLimit,
                AvailableBalanceUsd: availableBalance,
                Currency: "USD",
                ExchangeRate: 1m,
                AvailableBalanceConverted: availableBalance));
        }

        var normalizedCurrency = CurrencyHelper.Normalize(currency!);

        var rateResult = await _exchangeRateService.GetLatestRateAsync(normalizedCurrency, ct);
        if (!rateResult.IsSuccess)
            return Result<CardBalanceResult>.Failure(rateResult.Error!);

        var convertedBalance = Math.Round(availableBalance * rateResult.Value!.Rate, 2);

        return Result<CardBalanceResult>.Success(new CardBalanceResult(
            CardId: card.Id,
            Name: card.Name,
            CreditLimitUsd: card.CreditLimit,
            AvailableBalanceUsd: availableBalance,
            Currency: normalizedCurrency,
            ExchangeRate: rateResult.Value.Rate,
            AvailableBalanceConverted: convertedBalance));
    }
}
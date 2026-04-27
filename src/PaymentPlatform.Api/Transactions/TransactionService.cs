using PaymentPlatform.Api.Cards;
using PaymentPlatform.Api.Common;
using PaymentPlatform.Api.Exchange;

namespace PaymentPlatform.Api.Transactions;

public record TransactionResult(
    Guid Id,
    string Description,
    DateOnly TransactionDate,
    decimal OriginalAmountUsd,
    string Currency,
    decimal ExchangeRate,
    decimal ConvertedAmount);

public class TransactionService
{
    private readonly TransactionRepository _transactionRepository;
    private readonly CardRepository _cardRepository;
    private readonly ExchangeRateService _exchangeRateService;

    public TransactionService(
        TransactionRepository transactionRepository,
        CardRepository cardRepository,
        ExchangeRateService exchangeRateService)
    {
        _transactionRepository = transactionRepository;
        _cardRepository = cardRepository;
        _exchangeRateService = exchangeRateService;
    }

    public async Task<Result<Transaction>> CreateAsync(
        Guid cardId,
        string description,
        DateOnly transactionDate,
        decimal amount,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(description))
            return Result<Transaction>.Failure("Description cannot be empty.");

        if (amount <= 0)
            return Result<Transaction>.Failure("Amount must be greater than zero.");

        if (transactionDate > DateOnly.FromDateTime(DateTime.UtcNow))
            return Result<Transaction>.Failure("Transaction date cannot be in the future.");

        var card = await _cardRepository.GetByIdAsync(cardId, ct);
        if (card == null)
            return Result<Transaction>.Failure($"Card {cardId} not found.");

        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Description = description,
            TransactionDate = transactionDate,
            AmountUsd = Math.Round(amount, 2),
            CreatedAt = DateTime.UtcNow
        };

        await _transactionRepository.CreateAsync(transaction, ct);
        return Result<Transaction>.Success(transaction);
    }

    public async Task<Result<TransactionResult>> GetWithCurrencyAsync(Guid transactionId, string? currency, CancellationToken ct = default)
    {
        if (CurrencyHelper.IsNullOrEmpty(currency))
            return Result<TransactionResult>.Failure("Currency is required.");

        if (string.Equals(currency!.Trim(), "USD", StringComparison.OrdinalIgnoreCase))
        {
            var transaction = await _transactionRepository.GetByIdAsync(transactionId, ct);
            if (transaction == null)
                return Result<TransactionResult>.Failure($"Transaction {transactionId} not found.");

            return Result<TransactionResult>.Success(new TransactionResult(
                Id: transaction.Id,
                Description: transaction.Description,
                TransactionDate: transaction.TransactionDate,
                OriginalAmountUsd: transaction.AmountUsd,
                Currency: "USD",
                ExchangeRate: 1m,
                ConvertedAmount: transaction.AmountUsd));
        }

        var normalizedCurrency = CurrencyHelper.Normalize(currency!);

        var tx = await _transactionRepository.GetByIdAsync(transactionId, ct);
        if (tx == null)
            return Result<TransactionResult>.Failure($"Transaction {transactionId} not found.");

        var rateResult = await _exchangeRateService.GetRateForDateAsync(normalizedCurrency, tx.TransactionDate, ct);
        if (!rateResult.IsSuccess)
            return Result<TransactionResult>.Failure(rateResult.Error!);

        var convertedAmount = Math.Round(tx.AmountUsd * rateResult.Value!.Rate, 2);

        return Result<TransactionResult>.Success(new TransactionResult(
            Id: tx.Id,
            Description: tx.Description,
            TransactionDate: tx.TransactionDate,
            OriginalAmountUsd: tx.AmountUsd,
            Currency: normalizedCurrency,
            ExchangeRate: rateResult.Value.Rate,
            ConvertedAmount: convertedAmount));
    }
}
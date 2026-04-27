using PaymentPlatform.Api.Common;

namespace PaymentPlatform.Api.Exchange;

public class ExchangeRateService
{
    private readonly ExchangeRateClient _exchangeRateClient;
    private readonly ILogger<ExchangeRateService> _logger;

    public ExchangeRateService(ExchangeRateClient exchangeRateClient, ILogger<ExchangeRateService> logger)
    {
        _exchangeRateClient = exchangeRateClient;
        _logger = logger;
    }

    public async Task<Result<ExchangeRate>> GetRateForDateAsync(string currency, DateOnly transactionDate, CancellationToken ct = default)
    {
        var fromDate = transactionDate.AddMonths(-6);
        var toDate = transactionDate;

        var rates = await _exchangeRateClient.GetRatesAsync(currency, fromDate, toDate, ct);

        if (rates.Count == 0)
        {
            var error = $"No exchange rate available for '{currency}' within 6 months of {transactionDate:yyyy-MM-dd}";
            _logger.LogWarning("Exchange rate not found: {Error}", error);
            return Result<ExchangeRate>.Failure(error);
        }

        return Result<ExchangeRate>.Success(rates[0]);
    }

    public async Task<Result<ExchangeRate>> GetLatestRateAsync(string currency, CancellationToken ct = default)
    {
        var toDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var fromDate = toDate.AddYears(-1);

        var rates = await _exchangeRateClient.GetRatesAsync(currency, fromDate, toDate, ct);

        if (rates.Count == 0)
        {
            var error = $"No exchange rate available for '{currency}'";
            _logger.LogWarning("Exchange rate not found: {Error}", error);
            return Result<ExchangeRate>.Failure(error);
        }

        return Result<ExchangeRate>.Success(rates[0]);
    }
}


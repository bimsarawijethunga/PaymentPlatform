using Microsoft.Extensions.Logging;
using PaymentPlatform.Api.Exchange;

namespace PaymentPlatform.Tests.Exchange;

public class FakeExchangeRateClient : ExchangeRateClient
{
    private readonly List<ExchangeRate> _ratesToReturn;

    public FakeExchangeRateClient(List<ExchangeRate>? ratesToReturn = null)
    {
        _ratesToReturn = ratesToReturn ?? [];
    }

    public override async Task<List<ExchangeRate>> GetRatesAsync(
        string currency, DateOnly fromDate, DateOnly toDate, CancellationToken ct = default)
        => await Task.FromResult(_ratesToReturn);
}

public class ExchangeRateServiceTests
{
    [Fact]
    public async Task GetRateForDate_NoRatesReturned_ReturnsFailure()
    {
        var client = new FakeExchangeRateClient([]);
        var logger = new LoggerFactory().CreateLogger<ExchangeRateService>();
        var service = new ExchangeRateService(client, logger);

        var result = await service.GetRateForDateAsync("EUR", DateOnly.FromDateTime(DateTime.UtcNow));

        Assert.False(result.IsSuccess);
        Assert.Contains("No exchange rate available", result.Error!);
    }

    [Fact]
    public async Task GetRateForDate_RateExists_ReturnsSuccess()
    {
        var rate = new ExchangeRate("EUR", 0.92m, DateOnly.FromDateTime(DateTime.UtcNow));
        var client = new FakeExchangeRateClient([rate]);
        var logger = new LoggerFactory().CreateLogger<ExchangeRateService>();
        var service = new ExchangeRateService(client, logger);

        var result = await service.GetRateForDateAsync("EUR", DateOnly.FromDateTime(DateTime.UtcNow));

        Assert.True(result.IsSuccess);
        Assert.Equal(0.92m, result.Value!.Rate);
    }

    [Fact]
    public async Task GetLatestRate_NoRatesReturned_ReturnsFailure()
    {
        var client = new FakeExchangeRateClient([]);
        var logger = new LoggerFactory().CreateLogger<ExchangeRateService>();
        var service = new ExchangeRateService(client, logger);

        var result = await service.GetLatestRateAsync("Australia-Dollar");

        Assert.False(result.IsSuccess);
        Assert.Contains("No exchange rate available", result.Error!);
    }
}
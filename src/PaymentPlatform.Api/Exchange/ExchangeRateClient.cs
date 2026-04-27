using System.Text.Json;

namespace PaymentPlatform.Api.Exchange;

public class ExchangeRateClient
{
    private readonly HttpClient? _httpClient;
    private readonly ILogger<ExchangeRateClient>? _logger;
    private readonly string? _baseUrl;

    protected ExchangeRateClient() { }

    public ExchangeRateClient(HttpClient httpClient, ILogger<ExchangeRateClient> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _baseUrl = configuration["TreasuryApi:BaseUrl"]
            ?? throw new InvalidOperationException("TreasuryApi:BaseUrl is not configured.");
    }

    public virtual async Task<List<ExchangeRate>> GetRatesAsync(string currency, DateOnly fromDate, DateOnly toDate, CancellationToken ct = default)
    {
        if (_httpClient is null || _baseUrl is null)
            return [];

        try
        {
            var url = $"{_baseUrl}?" +
                $"filter=country_currency_desc:eq:{Uri.EscapeDataString(currency)},record_date:gte:{fromDate:yyyy-MM-dd},record_date:lte:{toDate:yyyy-MM-dd}" +
                $"&sort=-record_date" +
                $"&page[size]=1";

            _logger?.LogInformation("Requesting exchange rates from: {Url}", url);

            var response = await _httpClient.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);

            var rates = new List<ExchangeRate>();
            var dataArray = doc.RootElement.GetProperty("data");

            foreach (var item in dataArray.EnumerateArray())
            {
                var currencyValue = item.GetProperty("country_currency_desc").GetString();
                var rateValue = decimal.Parse(item.GetProperty("exchange_rate").GetString() ?? "0");
                var dateValue = DateOnly.Parse(item.GetProperty("record_date").GetString() ?? "");

                rates.Add(new ExchangeRate(currencyValue ?? "", rateValue, dateValue));
            }

            return rates;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error fetching exchange rates for {Currency}", currency);
            return [];
        }
    }
}
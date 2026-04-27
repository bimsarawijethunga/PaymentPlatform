using System.Net;
using System.Text.Json;

namespace PaymentPlatform.Tests.Transactions;

public class TransactionEndpointTests : IClassFixture<TestWebFactory>
{
    private readonly TestWebFactory _factory;
    private readonly HttpClient _client;

    public TransactionEndpointTests(TestWebFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<Guid> CreateCardAsync()
    {
        var request = new { name = "My Visa", creditLimit = 5000m };
        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync("/cards", content);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return Guid.Parse(doc.RootElement.GetProperty("data").GetString()!);
    }

    [Fact]
    public async Task CreateTransaction_ValidCard_Returns201()
    {
        var cardId = await CreateCardAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var request = new
        {
            description = "Test transaction",
            transactionDate = today.ToString("yyyy-MM-dd"),
            amount = 100m
        };

        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync($"/cards/{cardId}/transactions", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var dataElement = doc.RootElement.GetProperty("data");

        if (Guid.TryParse(dataElement.GetString(), out var parsedGuid))
            Assert.NotEqual(Guid.Empty, parsedGuid);
        else
            Assert.Fail("Data is not a valid GUID");
    }

    [Fact]
    public async Task CreateTransaction_InvalidCard_Returns400()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var request = new
        {
            description = "Test transaction",
            transactionDate = today.ToString("yyyy-MM-dd"),
            amount = 100m
        };

        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync($"/cards/{Guid.NewGuid()}/transactions", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateTransaction_FutureDate_Returns400()
    {
        var cardId = await CreateCardAsync();

        var request = new
        {
            description = "Future purchase",
            transactionDate = DateTime.UtcNow.AddDays(10).ToString("yyyy-MM-dd"),
            amount = 10.00m
        };

        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync($"/cards/{cardId}/transactions", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateTransaction_ZeroAmount_Returns400()
    {
        var cardId = await CreateCardAsync();

        var request = new
        {
            description = "Zero amount",
            transactionDate = "2024-10-01",
            amount = 0m
        };

        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync($"/cards/{cardId}/transactions", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateTransaction_EmptyDescription_Returns400()
    {
        var cardId = await CreateCardAsync();

        var request = new
        {
            description = "",
            transactionDate = "2024-10-01",
            amount = 10.00m
        };

        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync($"/cards/{cardId}/transactions", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetTransaction_UsdCurrency_ReturnsRate1()
    {
        var cardId = await CreateCardAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var createRequest = new
        {
            description = "Test transaction",
            transactionDate = today.ToString("yyyy-MM-dd"),
            amount = 100m
        };

        var createContent = new StringContent(
            JsonSerializer.Serialize(createRequest),
            System.Text.Encoding.UTF8,
            "application/json");

        var createResponse = await _client.PostAsync($"/cards/{cardId}/transactions", createContent);
        var createJson = await createResponse.Content.ReadAsStringAsync();
        using var createDoc = JsonDocument.Parse(createJson);
        var transactionId = Guid.Parse(createDoc.RootElement.GetProperty("data").GetString()!);

        var getResponse = await _client.GetAsync($"/transactions/{transactionId}?currency=USD");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var getJson = await getResponse.Content.ReadAsStringAsync();
        using var getDoc = JsonDocument.Parse(getJson);
        var data = getDoc.RootElement.GetProperty("data");

        Assert.Equal(1m, data.GetProperty("exchangeRate").GetDecimal());
        Assert.Equal(100m, data.GetProperty("convertedAmount").GetDecimal());
        Assert.Equal(100m, data.GetProperty("originalAmountUsd").GetDecimal());
    }

    [Fact]
    public async Task GetTransaction_EmptyCurrency_Returns400()
    {
        var cardId = await CreateCardAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var createRequest = new
        {
            description = "Coffee",
            transactionDate = today.ToString("yyyy-MM-dd"),
            amount = 4.50m
        };

        var createContent = new StringContent(
            JsonSerializer.Serialize(createRequest),
            System.Text.Encoding.UTF8,
            "application/json");

        var createResponse = await _client.PostAsync($"/cards/{cardId}/transactions", createContent);
        var createJson = await createResponse.Content.ReadAsStringAsync();
        using var createDoc = JsonDocument.Parse(createJson);
        var txId = Guid.Parse(createDoc.RootElement.GetProperty("data").GetString()!);

        var response = await _client.GetAsync($"/transactions/{txId}?currency=");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
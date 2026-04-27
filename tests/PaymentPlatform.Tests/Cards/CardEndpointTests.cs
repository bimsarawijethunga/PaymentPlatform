using System.Net;
using System.Text.Json;
using PaymentPlatform.Tests;

namespace PaymentPlatform.Tests.Cards;

public class CardEndpointTests : IClassFixture<TestWebFactory>
{
    private readonly TestWebFactory _factory;
    private readonly HttpClient _client;

    public CardEndpointTests(TestWebFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateCard_ValidRequest_Returns201WithId()
    {
        var request = new { name = "My Visa", creditLimit = 1000m };
        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync("/cards", content);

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
    public async Task CreateCard_NegativeCreditLimit_Returns400()
    {
        var request = new { name = "My Visa", creditLimit = -500m };
        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync("/cards", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateCard_ZeroCreditLimit_Returns400()
    {
        var request = new { name = "My Visa", creditLimit = 0m };
        var content = new StringContent(
            JsonSerializer.Serialize(request),
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync("/cards", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetBalance_NewCard_ReturnsFullCreditLimitInUsd()
    {
        var createRequest = new { name = "My Visa", creditLimit = 2000m };
        var createContent = new StringContent(
            JsonSerializer.Serialize(createRequest),
            System.Text.Encoding.UTF8,
            "application/json");

        var createResponse = await _client.PostAsync("/cards", createContent);
        var createJson = await createResponse.Content.ReadAsStringAsync();
        using var createDoc = JsonDocument.Parse(createJson);
        var cardId = Guid.Parse(createDoc.RootElement.GetProperty("data").GetString()!);

        var getResponse = await _client.GetAsync($"/cards/{cardId}/balance?currency=USD");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var getJson = await getResponse.Content.ReadAsStringAsync();
        using var getDoc = JsonDocument.Parse(getJson);
        var data = getDoc.RootElement.GetProperty("data");

        Assert.Equal(2000m, data.GetProperty("availableBalanceUsd").GetDecimal());
        Assert.Equal(1m, data.GetProperty("exchangeRate").GetDecimal());
    }

    [Fact]
    public async Task GetBalance_EmptyCurrency_Returns400()
    {
        var createRequest = new { name = "My Visa", creditLimit = 1000m };
        var createContent = new StringContent(
            JsonSerializer.Serialize(createRequest),
            System.Text.Encoding.UTF8,
            "application/json");

        var createResponse = await _client.PostAsync("/cards", createContent);
        var createJson = await createResponse.Content.ReadAsStringAsync();
        using var createDoc = JsonDocument.Parse(createJson);
        var cardId = Guid.Parse(createDoc.RootElement.GetProperty("data").GetString()!);

        var response = await _client.GetAsync($"/cards/{cardId}/balance?currency=");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetBalance_UnknownCard_Returns404()
    {
        var response = await _client.GetAsync($"/cards/{Guid.NewGuid()}/balance?currency=USD");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
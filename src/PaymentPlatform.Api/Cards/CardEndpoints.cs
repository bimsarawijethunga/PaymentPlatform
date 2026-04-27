using PaymentPlatform.Api.Common;

namespace PaymentPlatform.Api.Cards;

public static class CardEndpoints
{
    public static void MapCardEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/cards")
            .WithTags("Cards");

        group.MapPost("/", CreateCard)
            .WithName("CreateCard")
            .WithSummary("Create a new card")
            .WithDescription("Creates a new payment card with a name and credit limit.")
            .Produces<ApiResponse<Guid>>(StatusCodes.Status201Created)
            .ProducesProblem(400);

        group.MapGet("/{cardId:guid}/balance", GetBalance)
            .WithName("GetBalance")
            .WithSummary("Get card balance")
            .WithDescription("Retrieves the available balance for a card in the specified currency.")
            .Produces<ApiResponse<CardBalanceResult>>(StatusCodes.Status200OK)
            .ProducesProblem(404)
            .ProducesProblem(400);
    }

    private static async Task<IResult> CreateCard(
        CreateCardRequest request,
        CardService cardService,
        CancellationToken ct)
    {
        var result = await cardService.CreateAsync(request.Name, request.CreditLimit, ct);

        if (!result.IsSuccess)
            return Results.BadRequest(ApiResponse<object>.Fail(result.Error!));

        return Results.Created($"/cards/{result.Value!.Id}", ApiResponse<Guid>.Ok(result.Value.Id));
    }

    private static async Task<IResult> GetBalance(
        Guid cardId,
        string? currency,
        CardService cardService,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(currency))
            return Results.BadRequest(ApiResponse<object>.Fail("Currency is required."));

        var result = await cardService.GetBalanceAsync(cardId, currency, ct);

        if (!result.IsSuccess)
        {
            return result.Error!.Contains("not found")
                ? Results.NotFound(ApiResponse<object>.Fail(result.Error!))
                : Results.BadRequest(ApiResponse<object>.Fail(result.Error!));
        }

        return Results.Ok(ApiResponse<CardBalanceResult>.Ok(result.Value!));
    }
}
using PaymentPlatform.Api.Common;

namespace PaymentPlatform.Api.Transactions;

public static class TransactionEndpoints
{
    public static void MapTransactionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/cards/{cardId:guid}/transactions");
        var txGroup = app.MapGroup("/transactions");

        group.MapPost("/", CreateTransaction)
            .WithName("CreateTransaction")
            .WithSummary("Create a transaction")
            .WithDescription("Creates a new transaction for a specified card.")
            .Produces<ApiResponse<Guid>>(StatusCodes.Status201Created)
            .ProducesProblem(400)
            .ProducesProblem(404)
            .WithTags("Transactions");

        txGroup.MapGet("/{id:guid}", GetTransaction)
            .WithName("GetTransaction")
            .WithSummary("Get transaction details")
            .WithDescription("Retrieves transaction details in the specified currency.")
            .Produces<ApiResponse<TransactionResult>>(StatusCodes.Status200OK)
            .ProducesProblem(404)
            .ProducesProblem(400)
            .WithTags("Transactions");
    }

    private static async Task<IResult> CreateTransaction(
    Guid cardId,
    CreateTransactionRequest request,
    TransactionService transactionService,
    CancellationToken ct)
    {
        var result = await transactionService.CreateAsync(
            cardId,
            request.Description,
            request.TransactionDate,
            request.Amount);

        if (!result.IsSuccess)
            return Results.BadRequest(ApiResponse<object>.Fail(result.Error!));

        return Results.Created($"/transactions/{result.Value!.Id}", ApiResponse<Guid>.Ok(result.Value.Id));
    }

    private static async Task<IResult> GetTransaction(
        Guid id,
        string? currency,
        TransactionService transactionService,
        CancellationToken ct)
    {
        var result = await transactionService.GetWithCurrencyAsync(id, currency);

        if (!result.IsSuccess)
            return Results.BadRequest(ApiResponse<object>.Fail(result.Error!));

        return Results.Ok(ApiResponse<TransactionResult>.Ok(result.Value!));
    }
}
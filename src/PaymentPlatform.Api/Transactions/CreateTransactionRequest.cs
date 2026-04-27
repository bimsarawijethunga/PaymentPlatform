namespace PaymentPlatform.Api.Transactions;

public record CreateTransactionRequest(string Description, DateOnly TransactionDate, decimal Amount);

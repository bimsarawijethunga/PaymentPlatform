namespace PaymentPlatform.Api.Transactions;

public class Transaction
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateOnly TransactionDate { get; set; }
    public decimal AmountUsd { get; set; }
    public DateTime CreatedAt { get; set; }
}

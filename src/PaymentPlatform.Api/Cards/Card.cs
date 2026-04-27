namespace PaymentPlatform.Api.Cards;

public class Card
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = string.Empty;
    public decimal CreditLimit { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public ICollection<Transactions.Transaction> Transactions { get; init; } = [];
}
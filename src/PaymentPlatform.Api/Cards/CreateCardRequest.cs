namespace PaymentPlatform.Api.Cards;

public record CreateCardRequest(string Name, decimal CreditLimit);
namespace PaymentPlatform.Api.Exchange;

public record ExchangeRate(string Currency, decimal Rate, DateOnly EffectiveDate);

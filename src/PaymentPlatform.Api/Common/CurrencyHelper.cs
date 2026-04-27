namespace PaymentPlatform.Api.Common;

public static class CurrencyHelper
{
    public static bool IsNullOrEmpty(string? currency) =>
        string.IsNullOrWhiteSpace(currency);

    public static string Normalize(string currency) =>
        string.Join("-", currency
            .Split('-')
            .Select(word => string.IsNullOrEmpty(word) ? word : char.ToUpper(word[0]) + word[1..].ToLower()));
}
namespace PurchaseManagement.Core.Validators;

public static class Currencies
{
    private static readonly HashSet<string> Supported =
        new(StringComparer.OrdinalIgnoreCase) { "VND", "USD", "EUR", "CNY" };

    public static bool IsSupported(string? currency)
    {
        return currency is not null && Supported.Contains(currency.Trim());
    }
}

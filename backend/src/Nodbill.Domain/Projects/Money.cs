namespace Nodbill.Domain.Projects;

/// <summary>Currencies with two decimals. Amounts are always decimal, never a floating point number.</summary>
public static class Money
{
    public const decimal Max = 99_999_999.99m;
    public static readonly IReadOnlySet<string> Currencies = new HashSet<string> { "USD", "EUR", "GBP", "AUD", "CAD", "NZD", "SGD", "INR", "LKR", "AED" };

    /// <summary>USD 1,240.00, the same in every language.</summary>
    public static string Text(decimal amount, string currency) => FormattableString.Invariant($"{currency} {amount:N2}");

    public static bool IsAmount(decimal value) => value is >= 0 and <= Max && decimal.Round(value, 2) == value;
}

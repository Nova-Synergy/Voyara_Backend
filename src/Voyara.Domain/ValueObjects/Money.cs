namespace Voyara.Domain.ValueObjects;

/// <summary>
/// Represents a monetary value with a specific currency.
/// </summary>
public sealed class Money
{
    public decimal Amount { get; }

    public string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    /// <summary>
    /// Creates a new Money instance.
    /// </summary>
    /// <param name="amount">The monetary amount.</param>
    /// <param name="currency">The currency code.</param>
    /// <returns>A Money representing the specified amount and currency.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The amount is negative.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The currency is null, empty, or consists only of whitespace.
    /// </exception>
    public static Money Create(decimal amount, string currency)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Currency is required.", nameof(currency));
        }

        return new Money(amount, currency.Trim().ToUpperInvariant());
    }
}
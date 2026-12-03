using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Currency.Queries.ConvertCurrency;

/// <summary>Converts an amount between two supported currencies.</summary>
/// <param name="Amount">Non-negative amount in the source currency.</param>
/// <param name="From">Source currency.</param>
/// <param name="To">Target currency.</param>
public sealed record ConvertCurrencyQuery(decimal Amount, string From, string To)
    : IQuery<CurrencyConversionResponse>;

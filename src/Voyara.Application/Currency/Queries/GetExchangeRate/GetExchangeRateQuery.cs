using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Currency.Queries.GetExchangeRate;

/// <summary>Gets the exchange rate between two supported currencies.</summary>
/// <param name="From">Source currency.</param>
/// <param name="To">Target currency.</param>
public sealed record GetExchangeRateQuery(string From, string To) : IQuery<ExchangeRateResponse>;

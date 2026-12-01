using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Currency.Queries.GetSupportedCurrencies;

/// <summary>Lists the supported currencies.</summary>
public sealed record GetSupportedCurrenciesQuery : IQuery<IReadOnlyList<CurrencyResponse>>;

using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Currency.Queries.GetCurrencyByCode;

/// <summary>Gets one supported currency.</summary>
/// <param name="Code">ISO 4217 code in any casing.</param>
public sealed record GetCurrencyByCodeQuery(string Code) : IQuery<CurrencyResponse>;

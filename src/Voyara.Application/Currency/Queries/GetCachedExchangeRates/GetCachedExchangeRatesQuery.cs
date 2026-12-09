using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Currency.Queries.GetCachedExchangeRates;

/// <summary>Lists the cached exchange rates. Admin only.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetCachedExchangeRatesQuery : IQuery<IReadOnlyList<CachedExchangeRate>>;

using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Currency.Commands.ClearExchangeRateCache;

/// <summary>Removes cached exchange rates and returns how many were removed. Admin only.</summary>
/// <param name="Currency">Limits removal to pairs containing this currency; null removes everything.</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record ClearExchangeRateCacheCommand(string? Currency = null) : ICommand<int>;

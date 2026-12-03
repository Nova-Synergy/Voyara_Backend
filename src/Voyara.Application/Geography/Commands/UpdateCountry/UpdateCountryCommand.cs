using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Geography.Commands.UpdateCountry;

/// <summary>Command to update an existing country's default currency and time zone.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record UpdateCountryCommand(
    int Id,
    string DefaultCurrency,
    string TimeZone) : ICommand;

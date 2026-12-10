using Voyara.Application.Abstractions.Messaging;
using Voyara.Domain.Entities.Localization;

namespace Voyara.Application.Localization.Queries.GetLanguageByCode;

/// <summary>Gets one supported language.</summary>
/// <param name="Code">Language code (any casing).</param>
public sealed record GetLanguageByCodeQuery(string Code)
    : IQuery<Language>;

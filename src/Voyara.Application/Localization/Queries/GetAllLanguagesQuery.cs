using Voyara.Application.Abstractions.Messaging;
using Voyara.Domain.Entities.Localization;

namespace Voyara.Application.Localization.Queries.GetAllLanguages;

/// <summary>Gets every supported language ordered by code. Public, so clients can offer a language picker.</summary>
public sealed record GetAllLanguagesQuery
    : IQuery<IReadOnlyList<Language>>;

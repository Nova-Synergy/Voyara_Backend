using FluentValidation;
using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Repositories.Culture_Rules;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CultureRules.Queries;

/// <summary>Handles <see cref="GetLocalRuleByIdQuery"/>.</summary>
public sealed class GetLocalRuleByIdQueryHandler : IRequestHandler<GetLocalRuleByIdQuery, Result<LocalRuleResponse>>
{
    private readonly ILocalRuleRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetLocalRuleByIdQueryHandler(ILocalRuleRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<LocalRuleResponse>> Handle(GetLocalRuleByIdQuery request, CancellationToken cancellationToken)
    {
        var rule = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (rule is null || !RuleKinds.Contains(request.Kind, rule.Type))
        {
            return Result.Failure<LocalRuleResponse>(CultureRuleErrors.NotFound(request.Id));
        }

        return LocalRuleResponse.From(rule);
    }
}

/// <summary>Handles <see cref="ListLocalRulesQuery"/>.</summary>
public sealed class ListLocalRulesQueryHandler : IRequestHandler<ListLocalRulesQuery, Result<PagedResult<LocalRuleResponse>>>
{
    private readonly ILocalRuleReader _reader;

    /// <summary>Creates the handler.</summary>
    public ListLocalRulesQueryHandler(ILocalRuleReader reader) => _reader = reader;

    /// <inheritdoc />
    public async Task<Result<PagedResult<LocalRuleResponse>>> Handle(
        ListLocalRulesQuery request, CancellationToken cancellationToken)
    {
        var types = RuleKinds.TypesOf(request.Kind);
        if (request.Type is { } type)
        {
            if (!types.Contains(type))
            {
                return Result.Failure<PagedResult<LocalRuleResponse>>(CultureRuleErrors.TypeNotInKind);
            }

            types = [type];
        }

        var filter = new LocalRuleFilter(
            types, request.ScopeType, request.ScopeId?.Trim(), request.IsOfficial, request.Page, request.PageSize);
        var (items, total) = await _reader.ListAsync(filter, cancellationToken);

        return new PagedResult<LocalRuleResponse>(
            items.Select(LocalRuleResponse.From).ToList(), total, request.Page, request.PageSize);
    }
}

/// <summary>Handles <see cref="GetDestinationCultureRulesQuery"/>.</summary>
public sealed class GetDestinationCultureRulesQueryHandler
    : IRequestHandler<GetDestinationCultureRulesQuery, Result<DestinationCultureRulesResponse>>
{
    private const string FallbackLanguage = "en";

    private readonly IRuleScopeLookup _scopeLookup;
    private readonly ILocalRuleRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetDestinationCultureRulesQueryHandler(IRuleScopeLookup scopeLookup, ILocalRuleRepository repository)
    {
        _scopeLookup = scopeLookup;
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<Result<DestinationCultureRulesResponse>> Handle(
        GetDestinationCultureRulesQuery request, CancellationToken cancellationToken)
    {
        var destination = await _scopeLookup.GetDestinationAsync(request.DestinationId, cancellationToken);
        if (destination is null || !destination.IsPublished)
        {
            return Result.Failure<DestinationCultureRulesResponse>(CultureRuleErrors.DestinationNotFound(request.DestinationId));
        }

        var scopes = new[]
        {
            RuleScope.ForDestination(destination.DestinationId),
            RuleScope.ForCity(destination.CityId),
            RuleScope.ForCountry(destination.CountryId)
        };
        if (scopes.Any(s => s.IsFailure))
        {
            return Result.Failure<DestinationCultureRulesResponse>(CultureRuleErrors.InvalidScopeId);
        }

        var rules = await _repository.ListByScopesAsync(scopes.Select(s => s.Value).ToList(), cancellationToken);
        var language = (request.Language ?? FallbackLanguage).Trim();

        var effective = rules
            .Where(r => request.Kind is null || RuleKinds.Contains(request.Kind.Value, r.Type))
            .OrderByDescending(r => LevelOrder(r.Scope.Type))
            .ThenBy(r => r.Type)
            .ThenBy(r => r.Id)
            .Select(r => (Rule: r, Translation: PickTranslation(r, language)))
            .Where(x => x.Translation is not null)
            .Select(x => new EffectiveRuleResponse(
                x.Rule.Id, x.Rule.Type, x.Rule.Scope.Type, x.Rule.IsOfficial, x.Rule.Source, x.Rule.LastReviewedAt,
                x.Translation!.LanguageCode, x.Translation.Title, x.Translation.Content))
            .ToList();

        return new DestinationCultureRulesResponse(
            destination.DestinationId,
            language,
            effective.Where(r => RuleKinds.KindOf(r.Type) == RuleKind.Culture).ToList(),
            effective.Where(r => RuleKinds.KindOf(r.Type) == RuleKind.Customs).ToList(),
            effective.Where(r => RuleKinds.KindOf(r.Type) == RuleKind.LocalRules).ToList());
    }

    // Destination rules first, then city, then country.
    private static int LevelOrder(Voyara.Domain.Enums.ScopeType type) => type switch
    {
        Voyara.Domain.Enums.ScopeType.Destination => 2,
        Voyara.Domain.Enums.ScopeType.City => 1,
        _ => 0
    };

    /// <summary>Exact language, then the base language (ar-EG to ar), then English, then the first translation.</summary>
    internal static LocalRuleTranslation? PickTranslation(LocalRule rule, string language)
    {
        var baseLanguage = language.Split('-')[0];
        return Find(language) ?? Find(baseLanguage) ?? Find(FallbackLanguage)
            ?? rule.Translations.OrderBy(t => t.LanguageCode, StringComparer.OrdinalIgnoreCase).FirstOrDefault();

        LocalRuleTranslation? Find(string code) => rule.Translations.FirstOrDefault(
            t => string.Equals(t.LanguageCode, code, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Validates <see cref="ListLocalRulesQuery"/>.</summary>
public sealed class ListLocalRulesQueryValidator : AbstractValidator<ListLocalRulesQuery>
{
    /// <summary>Creates the validator.</summary>
    public ListLocalRulesQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.ScopeType).IsInEnum().When(x => x.ScopeType.HasValue);
        RuleFor(x => x.Type).IsInEnum().When(x => x.Type.HasValue);
        RuleFor(x => x.ScopeId).NotEmpty().When(x => x.ScopeType.HasValue)
            .WithMessage("ScopeId is required together with ScopeType.");
        RuleFor(x => x.ScopeType).NotNull().When(x => !string.IsNullOrWhiteSpace(x.ScopeId))
            .WithMessage("ScopeType is required together with ScopeId.");
    }
}

/// <summary>Validates <see cref="GetDestinationCultureRulesQuery"/>.</summary>
public sealed class GetDestinationCultureRulesQueryValidator : AbstractValidator<GetDestinationCultureRulesQuery>
{
    /// <summary>Creates the validator.</summary>
    public GetDestinationCultureRulesQueryValidator()
    {
        RuleFor(x => x.DestinationId).NotEmpty();
        RuleFor(x => x.Language).MaximumLength(LocalRuleTranslation.MaxLanguageCodeLength);
        RuleFor(x => x.Kind).IsInEnum().When(x => x.Kind.HasValue);
    }
}

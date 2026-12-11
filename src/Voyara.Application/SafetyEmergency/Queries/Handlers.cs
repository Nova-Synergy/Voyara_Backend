using FluentValidation;
using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.SafetyEmergency.Queries;

/// <summary>Handles <see cref="GetSafetyGuideByIdQuery"/>.</summary>
public sealed class GetSafetyGuideByIdQueryHandler : IRequestHandler<GetSafetyGuideByIdQuery, Result<SafetyGuideResponse>>
{
    private readonly ISafetyGuideRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetSafetyGuideByIdQueryHandler(ISafetyGuideRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<SafetyGuideResponse>> Handle(GetSafetyGuideByIdQuery request, CancellationToken cancellationToken)
    {
        var guide = await _repository.GetByIdAsync(request.Id, cancellationToken);
        return guide is null
            ? Result.Failure<SafetyGuideResponse>(SafetyEmergencyErrors.GuideNotFound(request.Id))
            : SafetyGuideResponse.From(guide);
    }
}

/// <summary>Handles <see cref="ListSafetyGuidesQuery"/>.</summary>
public sealed class ListSafetyGuidesQueryHandler : IRequestHandler<ListSafetyGuidesQuery, Result<PagedResult<SafetyGuideResponse>>>
{
    private readonly ISafetyGuideRepository _repository;

    /// <summary>Creates the handler.</summary>
    public ListSafetyGuidesQueryHandler(ISafetyGuideRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<PagedResult<SafetyGuideResponse>>> Handle(
        ListSafetyGuidesQuery request, CancellationToken cancellationToken)
    {
        var (items, total) = await _repository.ListAsync(request.Search?.Trim(), request.Page, request.PageSize, cancellationToken);
        return new PagedResult<SafetyGuideResponse>(
            items.Select(SafetyGuideResponse.From).ToList(), total, request.Page, request.PageSize);
    }
}

/// <summary>Handles <see cref="GetEmbassyContactByIdQuery"/>.</summary>
public sealed class GetEmbassyContactByIdQueryHandler : IRequestHandler<GetEmbassyContactByIdQuery, Result<EmbassyContactResponse>>
{
    private readonly IEmbassyContactRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetEmbassyContactByIdQueryHandler(IEmbassyContactRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<EmbassyContactResponse>> Handle(GetEmbassyContactByIdQuery request, CancellationToken cancellationToken)
    {
        var embassy = await _repository.GetByIdAsync(request.Id, cancellationToken);
        return embassy is null
            ? Result.Failure<EmbassyContactResponse>(SafetyEmergencyErrors.EmbassyNotFound(request.Id))
            : EmbassyContactResponse.From(embassy);
    }
}

/// <summary>Handles <see cref="ListEmbassyContactsQuery"/>.</summary>
public sealed class ListEmbassyContactsQueryHandler
    : IRequestHandler<ListEmbassyContactsQuery, Result<PagedResult<EmbassyContactResponse>>>
{
    private readonly IEmbassyContactRepository _repository;

    /// <summary>Creates the handler.</summary>
    public ListEmbassyContactsQueryHandler(IEmbassyContactRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<PagedResult<EmbassyContactResponse>>> Handle(
        ListEmbassyContactsQuery request, CancellationToken cancellationToken)
    {
        var (items, total) = await _repository.ListAsync(
            request.HostCountryCode?.Trim().ToUpperInvariant(),
            request.NationalityCode?.Trim().ToUpperInvariant(),
            request.Page, request.PageSize, cancellationToken);
        return new PagedResult<EmbassyContactResponse>(
            items.Select(EmbassyContactResponse.From).ToList(), total, request.Page, request.PageSize);
    }
}

/// <summary>Handles <see cref="GetEmergencyContactByIdQuery"/>.</summary>
public sealed class GetEmergencyContactByIdQueryHandler
    : IRequestHandler<GetEmergencyContactByIdQuery, Result<EmergencyContactResponse>>
{
    private readonly IEmergencyContactRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetEmergencyContactByIdQueryHandler(IEmergencyContactRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<EmergencyContactResponse>> Handle(
        GetEmergencyContactByIdQuery request, CancellationToken cancellationToken)
    {
        var contact = await _repository.GetByIdAsync(request.Id, cancellationToken);
        return contact is null
            ? Result.Failure<EmergencyContactResponse>(SafetyEmergencyErrors.ContactNotFound(request.Id))
            : EmergencyContactResponse.From(contact);
    }
}

/// <summary>Handles <see cref="ListEmergencyContactsQuery"/>.</summary>
public sealed class ListEmergencyContactsQueryHandler
    : IRequestHandler<ListEmergencyContactsQuery, Result<PagedResult<EmergencyContactResponse>>>
{
    private readonly IEmergencyContactRepository _repository;

    /// <summary>Creates the handler.</summary>
    public ListEmergencyContactsQueryHandler(IEmergencyContactRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<PagedResult<EmergencyContactResponse>>> Handle(
        ListEmergencyContactsQuery request, CancellationToken cancellationToken)
    {
        var (items, total) = await _repository.ListAsync(
            request.Type, request.ScopeType, request.ScopeId?.Trim(), request.Page, request.PageSize, cancellationToken);
        return new PagedResult<EmergencyContactResponse>(
            items.Select(EmergencyContactResponse.From).ToList(), total, request.Page, request.PageSize);
    }
}

/// <summary>Handles <see cref="GetDestinationSafetyQuery"/>.</summary>
public sealed class GetDestinationSafetyQueryHandler : IRequestHandler<GetDestinationSafetyQuery, Result<DestinationSafetyResponse>>
{
    private readonly ISafetyScopeLookup _scopeLookup;
    private readonly IEmergencyContactRepository _contacts;
    private readonly IEmbassyContactRepository _embassies;
    private readonly ISafetyGuideRepository _guides;

    /// <summary>Creates the handler.</summary>
    public GetDestinationSafetyQueryHandler(
        ISafetyScopeLookup scopeLookup,
        IEmergencyContactRepository contacts,
        IEmbassyContactRepository embassies,
        ISafetyGuideRepository guides)
    {
        _scopeLookup = scopeLookup;
        _contacts = contacts;
        _embassies = embassies;
        _guides = guides;
    }

    /// <inheritdoc />
    public async Task<Result<DestinationSafetyResponse>> Handle(
        GetDestinationSafetyQuery request, CancellationToken cancellationToken)
    {
        var destination = await _scopeLookup.GetDestinationAsync(request.DestinationId, cancellationToken);
        if (destination is null || !destination.IsPublished)
        {
            return Result.Failure<DestinationSafetyResponse>(SafetyEmergencyErrors.DestinationNotFound(request.DestinationId));
        }

        var scopes = new[]
        {
            RuleScope.ForDestination(destination.DestinationId),
            RuleScope.ForCity(destination.CityId),
            RuleScope.ForCountry(destination.CountryId)
        };
        if (scopes.Any(s => s.IsFailure))
        {
            return Result.Failure<DestinationSafetyResponse>(SafetyEmergencyErrors.InvalidScopeId);
        }

        var contacts = await _contacts.ListByScopesAsync(scopes.Select(s => s.Value).ToList(), cancellationToken);
        var embassies = await _embassies.ListByHostCountryAsync(
            destination.CountryCode, request.NationalityCode?.Trim().ToUpperInvariant(), cancellationToken);
        var guides = await _guides.ListAllAsync(cancellationToken);

        return new DestinationSafetyResponse(
            destination.DestinationId,
            destination.CountryCode,
            contacts
                .OrderByDescending(c => LevelOrder(c.Scope.Type)) // destination first, then city, then country
                .ThenBy(c => c.Type)
                .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.Id)
                .Select(EmergencyContactResponse.From)
                .ToList(),
            embassies
                .OrderBy(e => e.RepresentedNationalityCode, StringComparer.Ordinal)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .Select(EmbassyContactResponse.From)
                .ToList(),
            guides.Select(SafetyGuideResponse.From).ToList());
    }

    private static int LevelOrder(ScopeType type) => type switch
    {
        ScopeType.Destination => 2,
        ScopeType.City => 1,
        _ => 0
    };
}

/// <summary>Validates <see cref="ListSafetyGuidesQuery"/>.</summary>
public sealed class ListSafetyGuidesQueryValidator : AbstractValidator<ListSafetyGuidesQuery>
{
    /// <summary>Creates the validator.</summary>
    public ListSafetyGuidesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(200);
    }
}

/// <summary>Validates <see cref="ListEmbassyContactsQuery"/>.</summary>
public sealed class ListEmbassyContactsQueryValidator : AbstractValidator<ListEmbassyContactsQuery>
{
    /// <summary>Creates the validator.</summary>
    public ListEmbassyContactsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.HostCountryCode).Matches("^[A-Za-z]{2}$").When(x => !string.IsNullOrWhiteSpace(x.HostCountryCode));
        RuleFor(x => x.NationalityCode).Matches("^[A-Za-z]{2}$").When(x => !string.IsNullOrWhiteSpace(x.NationalityCode));
    }
}

/// <summary>Validates <see cref="ListEmergencyContactsQuery"/>.</summary>
public sealed class ListEmergencyContactsQueryValidator : AbstractValidator<ListEmergencyContactsQuery>
{
    /// <summary>Creates the validator.</summary>
    public ListEmergencyContactsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Type).IsInEnum().When(x => x.Type.HasValue);
        RuleFor(x => x.ScopeType).IsInEnum().When(x => x.ScopeType.HasValue);
        RuleFor(x => x.ScopeId).NotEmpty().When(x => x.ScopeType.HasValue)
            .WithMessage("ScopeId is required together with ScopeType.");
        RuleFor(x => x.ScopeType).NotNull().When(x => !string.IsNullOrWhiteSpace(x.ScopeId))
            .WithMessage("ScopeType is required together with ScopeId.");
    }
}

/// <summary>Validates <see cref="GetDestinationSafetyQuery"/>.</summary>
public sealed class GetDestinationSafetyQueryValidator : AbstractValidator<GetDestinationSafetyQuery>
{
    /// <summary>Creates the validator.</summary>
    public GetDestinationSafetyQueryValidator()
    {
        RuleFor(x => x.DestinationId).NotEmpty();
        RuleFor(x => x.NationalityCode).Matches("^[A-Za-z]{2}$").When(x => !string.IsNullOrWhiteSpace(x.NationalityCode));
    }
}

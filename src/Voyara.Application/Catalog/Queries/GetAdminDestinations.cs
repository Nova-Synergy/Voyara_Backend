using MediatR;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Queries.GetAdminDestinations;

/// <summary>A destination as the admin screens need it, whatever its status.</summary>
public sealed record AdminDestinationResponse(
    Guid Id,
    string Name,
    string? Description,
    string Status,
    Guid CityId,
    Guid CategoryId,
    int EstimatedVisitMinutes,
    double Latitude,
    double Longitude,
    double AverageRating,
    int ReviewCount)
{
    /// <summary>Creates the read model; the English text is used when there is one.</summary>
    public static AdminDestinationResponse From(Destination destination)
    {
        var translation = destination.GetTranslation("en");
        return new AdminDestinationResponse(
            destination.Id,
            translation.Name,
            translation.Description,
            destination.Status.ToString(),
            destination.CityId,
            destination.CategoryId,
            destination.EstimatedVisitMinutes,
            destination.Location.Latitude,
            destination.Location.Longitude,
            destination.AverageRating,
            destination.ReviewCount);
    }
}

/// <summary>Lists destinations of every status (the public search only returns published ones).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetAdminDestinationsQuery(string? Search, DestinationStatus? Status, int Page, int PageSize)
    : IQuery<PagedResult<AdminDestinationResponse>>;

/// <summary>Handles <see cref="GetAdminDestinationsQuery"/>.</summary>
public sealed class GetAdminDestinationsQueryHandler
    : IRequestHandler<GetAdminDestinationsQuery, Result<PagedResult<AdminDestinationResponse>>>
{
    private readonly IDestinationRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetAdminDestinationsQueryHandler(IDestinationRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<PagedResult<AdminDestinationResponse>>> Handle(
        GetAdminDestinationsQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Clamp(request.Page, 1, 100_000);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var destinations = await _repository.SearchAsync(
            request.Search, request.Status, (page - 1) * pageSize, pageSize, cancellationToken);
        var total = await _repository.CountAsync(request.Search, request.Status, cancellationToken);

        return new PagedResult<AdminDestinationResponse>(
            destinations.Select(AdminDestinationResponse.From).ToList(), total, page, pageSize);
    }
}

/// <summary>One destination of any status, for the admin edit form.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetAdminDestinationByIdQuery(Guid Id) : IQuery<AdminDestinationResponse>;

/// <summary>Handles <see cref="GetAdminDestinationByIdQuery"/>.</summary>
public sealed class GetAdminDestinationByIdQueryHandler
    : IRequestHandler<GetAdminDestinationByIdQuery, Result<AdminDestinationResponse>>
{
    private readonly IDestinationRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetAdminDestinationByIdQueryHandler(IDestinationRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<AdminDestinationResponse>> Handle(
        GetAdminDestinationByIdQuery request,
        CancellationToken cancellationToken)
    {
        var destination = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (destination is null)
        {
            return Result.Failure<AdminDestinationResponse>(Error.NotFound(
                "Destination.NotFound",
                $"Destination '{request.Id}' was not found."));
        }

        return AdminDestinationResponse.From(destination);
    }
}

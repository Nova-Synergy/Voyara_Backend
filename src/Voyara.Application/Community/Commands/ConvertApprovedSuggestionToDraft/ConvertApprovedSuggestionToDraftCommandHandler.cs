using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Community;
using Voyara.Domain.Repositories.Geography;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Commands.ConvertApprovedSuggestionToDraft;

public sealed class ConvertApprovedSuggestionToDraftCommandHandler
    : IRequestHandler<ConvertApprovedSuggestionToDraftCommand, Result<Guid>>
{
    private const string DefaultLanguage = "en";
    private readonly IPlaceSuggestionRepository _suggestions;
    private readonly IDestinationRepository _destinations;
    private readonly ICityRepository _cities;
    private readonly ICategoryRepository _categories;
    private readonly IUnitOfWork _unitOfWork;

    public ConvertApprovedSuggestionToDraftCommandHandler(
        IPlaceSuggestionRepository suggestions,
        IDestinationRepository destinations,
        ICityRepository cities,
        ICategoryRepository categories,
        IUnitOfWork unitOfWork)
    {
        _suggestions = suggestions;
        _destinations = destinations;
        _cities = cities;
        _categories = categories;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(ConvertApprovedSuggestionToDraftCommand request, CancellationToken cancellationToken)
    {
        var suggestion = await _suggestions.GetByIdAsync(request.SuggestionId, cancellationToken);
        if (suggestion is null)
            return Result.Failure<Guid>(Error.NotFound("PlaceSuggestion.NotFound", "Place suggestion was not found."));
        if (suggestion.Status != SuggestionStatus.Approved)
            return Result.Failure<Guid>(PlaceSuggestionErrors.NotApproved);
        if (suggestion.DestinationId.HasValue)
            return Result.Failure<Guid>(PlaceSuggestionErrors.AlreadyLinked);

        var category = await _categories.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
            return Result.Failure<Guid>(Error.NotFound("Destination.CategoryNotFound", "Category was not found."));
        if (!category.IsActive)
            return Result.Failure<Guid>(Error.Conflict("Destination.CategoryInactive", "Category is inactive."));

        var city = await _cities.GetByIdAsync(request.CityId, cancellationToken);
        if (city is null)
            return Result.Failure<Guid>(Error.NotFound("Destination.CityNotFound", "City was not found."));
        if (!city.IsActive || !city.Country.IsActive)
            return Result.Failure<Guid>(Error.Conflict("Destination.CityInactive", "City or its country is inactive."));

        var destination = Destination.Create(
            suggestion.Location,
            city.Id,
            category.Id,
            request.EstimatedVisitMinutes,
            DefaultLanguage,
            suggestion.Name,
            suggestion.Description,
            cultureNotes: null);

        var linkResult = suggestion.LinkDestination(destination.Id);
        if (linkResult.IsFailure)
            return Result.Failure<Guid>(linkResult.Error);

        _destinations.Add(destination);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(destination.Id);
    }
}

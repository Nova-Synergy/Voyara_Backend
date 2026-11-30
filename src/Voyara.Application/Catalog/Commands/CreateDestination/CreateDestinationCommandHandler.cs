using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Geography;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Commands.CreateDestination;

public sealed class CreateDestinationCommandHandler : IRequestHandler<CreateDestinationCommand, Result<Guid>>
{
    private readonly IDestinationRepository _destinationRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ICityRepository _cityRepository;
    private const string DefaultLanguage = "en";

    private readonly IUnitOfWork _unitOfWork;

    public CreateDestinationCommandHandler(
        IDestinationRepository destinationRepository,
        ICategoryRepository categoryRepository,
        ICityRepository cityRepository,
        IUnitOfWork unitOfWork)
    {
        _destinationRepository = destinationRepository;
        _categoryRepository = categoryRepository;
        _cityRepository = cityRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(CreateDestinationCommand request, CancellationToken cancellationToken)
    {
        var location = GeoPoint.Create(request.Latitude, request.Longitude);
        if (location.IsFailure)
        {
            return Result.Failure<Guid>(location.Error);
        }

        // The destination is attached to the real city and category chosen by the caller (never invented ones).
        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result.Failure<Guid>(CreateDestinationErrors.CategoryNotFound(request.CategoryId));
        }

        if (!category.IsActive)
        {
            return Result.Failure<Guid>(CreateDestinationErrors.CategoryInactive);
        }

        var city = await _cityRepository.GetByIdAsync(request.CityId, cancellationToken);
        if (city is null)
        {
            return Result.Failure<Guid>(CreateDestinationErrors.CityNotFound(request.CityId));
        }

        if (!city.IsActive || !city.Country.IsActive)
        {
            return Result.Failure<Guid>(CreateDestinationErrors.CityInactive);
        }

        var destination = Destination.Create(
            location.Value,
            city.Id,
            category.Id,
            request.EstimatedVisitMinutes,
            DefaultLanguage,
            request.Name,
            request.Description,
            cultureNotes: null);

        _destinationRepository.Add(destination);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return destination.Id;
    }
}

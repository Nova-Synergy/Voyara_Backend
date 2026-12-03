using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Repositories.Geography;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Geography.Commands.CreateCountry;

/// <summary>Handles <see cref="CreateCountryCommand"/>.</summary>
public sealed class CreateCountryCommandHandler
    : IRequestHandler<CreateCountryCommand, Result<int>>
{
    private readonly ICountryRepository _countryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCountryCommandHandler(
        ICountryRepository countryRepository,
        IUnitOfWork unitOfWork)
    {
        _countryRepository = countryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<int>> Handle(
        CreateCountryCommand request,
        CancellationToken cancellationToken)
    {
        if (await _countryRepository.ExistsByIsoCodeAsync(request.IsoCode, cancellationToken))
        {
            return Result.Failure<int>(
                Error.Conflict(
                    "Country.DuplicateIsoCode",
                    $"A country with ISO code '{request.IsoCode.Trim().ToUpperInvariant()}' already exists."));
        }

        var country = Country.Create(
            request.IsoCode,
            request.DefaultCurrency,
            request.TimeZone);

        _countryRepository.Add(country);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(country.Id);
    }
}

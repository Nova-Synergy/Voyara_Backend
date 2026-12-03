using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Repositories.Geography;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Geography.Commands.UpdateCountry;

/// <summary>Handles <see cref="UpdateCountryCommand"/>.</summary>
public sealed class UpdateCountryCommandHandler
    : IRequestHandler<UpdateCountryCommand, Result>
{
    private readonly ICountryRepository _countryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateCountryCommandHandler(
        ICountryRepository countryRepository,
        IUnitOfWork unitOfWork)
    {
        _countryRepository = countryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateCountryCommand request,
        CancellationToken cancellationToken)
    {
        var country = await _countryRepository.GetByIdAsync(request.Id, cancellationToken);

        if (country is null)
        {
            return Result.Failure(
                Error.NotFound(
                    "Country.NotFound",
                    $"Country with ID '{request.Id}' was not found."));
        }

        country.Update(request.DefaultCurrency, request.TimeZone);
        _countryRepository.Update(country);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

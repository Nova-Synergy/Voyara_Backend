using Voyara.Application.Abstractions;
using Voyara.Application.Geography.Commands.ActivateCountry;
using Voyara.Application.Geography.Commands.CreateCountry;
using Voyara.Application.Geography.Commands.DeactivateCountry;
using Voyara.Application.Geography.Commands.UpdateCountry;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Repositories.Geography;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Geography;

public sealed class CountriesHandlersTests
{
    [Fact]
    public async Task CreateCountry_ShouldSucceed_WhenIsoCodeDoesNotExist()
    {
        var repo = new FakeCountryRepository();
        var uow = new FakeUnitOfWork();
        var handler = new CreateCountryCommandHandler(repo, uow);

        var result = await handler.Handle(new CreateCountryCommand("eg", "egp", "Africa/Cairo"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Single(repo.Countries);
        Assert.Equal("EG", repo.Countries[0].IsoCode);
        Assert.Equal("EGP", repo.Countries[0].DefaultCurrency);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task CreateCountry_ShouldReturnConflict_WhenIsoCodeAlreadyExists()
    {
        var repo = new FakeCountryRepository();
        repo.Countries.Add(Country.Create("EG", "EGP", "Africa/Cairo"));
        var uow = new FakeUnitOfWork();
        var handler = new CreateCountryCommandHandler(repo, uow);

        var result = await handler.Handle(new CreateCountryCommand("eg", "EGP", "Africa/Cairo"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(0, uow.SaveCalls);
    }

    [Fact]
    public async Task UpdateCountry_ShouldReturnNotFound_WhenCountryMissing()
    {
        var repo = new FakeCountryRepository();
        var uow = new FakeUnitOfWork();
        var handler = new UpdateCountryCommandHandler(repo, uow);

        var result = await handler.Handle(new UpdateCountryCommand(99, "USD", "America/New_York"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task UpdateCountry_ShouldUpdateCurrencyAndTimeZone_WhenFound()
    {
        var repo = new FakeCountryRepository();
        var country = Country.Create("EG", "EGP", "Africa/Cairo");
        repo.Countries.Add(country);
        var uow = new FakeUnitOfWork();
        var handler = new UpdateCountryCommandHandler(repo, uow);

        var result = await handler.Handle(new UpdateCountryCommand(country.Id, "usd", "UTC"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("USD", country.DefaultCurrency);
        Assert.Equal("UTC", country.TimeZone);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task DeactivateAndActivateCountry_ShouldToggleIsActive()
    {
        var repo = new FakeCountryRepository();
        var country = Country.Create("EG", "EGP", "Africa/Cairo");
        repo.Countries.Add(country);
        var uow = new FakeUnitOfWork();

        var deactivate = new DeactivateCountryCommandHandler(repo, uow);
        var res1 = await deactivate.Handle(new DeactivateCountryCommand(country.Id), TestContext.Current.CancellationToken);
        Assert.True(res1.IsSuccess);
        Assert.False(country.IsActive);

        var res2 = await deactivate.Handle(new DeactivateCountryCommand(country.Id), TestContext.Current.CancellationToken);
        Assert.True(res2.IsFailure);
        Assert.Equal(ErrorType.Conflict, res2.Error.Type);

        var activate = new ActivateCountryCommandHandler(repo, uow);
        var res3 = await activate.Handle(new ActivateCountryCommand(country.Id), TestContext.Current.CancellationToken);
        Assert.True(res3.IsSuccess);
        Assert.True(country.IsActive);
    }

    [Fact]
    public void Validators_ShouldRejectInvalidInputs()
    {
        var createValidator = new CreateCountryCommandValidator();
        Assert.False(createValidator.Validate(new CreateCountryCommand("E", "EGP", "UTC")).IsValid);
        Assert.False(createValidator.Validate(new CreateCountryCommand("EG", "EG", "UTC")).IsValid);
        Assert.False(createValidator.Validate(new CreateCountryCommand("EG", "EGP", "")).IsValid);
        Assert.True(createValidator.Validate(new CreateCountryCommand("EG", "EGP", "Africa/Cairo")).IsValid);

        var updateValidator = new UpdateCountryCommandValidator();
        Assert.False(updateValidator.Validate(new UpdateCountryCommand(0, "EGP", "UTC")).IsValid);
        Assert.False(updateValidator.Validate(new UpdateCountryCommand(1, "E1P", "UTC")).IsValid);
        Assert.True(updateValidator.Validate(new UpdateCountryCommand(1, "EGP", "UTC")).IsValid);
    }

    private sealed class FakeCountryRepository : ICountryRepository
    {
        public List<Country> Countries { get; } = new();

        public Task<IReadOnlyList<Country>> GetAllAsync(bool? isActive = null, string? search = null, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Country>>(Countries);

        public Task<Country?> GetByIdWithCitiesAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(Countries.FirstOrDefault(c => c.Id == id));

        public Task<Country?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(Countries.FirstOrDefault(c => c.Id == id));

        public Task<Country?> GetByCityIdAsync(Guid cityId, CancellationToken cancellationToken = default)
            => Task.FromResult(Countries.FirstOrDefault(c => c.Cities.Any(city => city.Id == cityId)));

        public Task<bool> ExistsByIsoCodeAsync(string isoCode, CancellationToken cancellationToken = default)
        {
            var normalized = isoCode.Trim().ToUpperInvariant();
            return Task.FromResult(Countries.Any(c => c.IsoCode == normalized));
        }

        public void Add(Country country) => Countries.Add(country);

        public void Update(Country country) { }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.FromResult(1);
        }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}

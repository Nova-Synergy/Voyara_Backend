
using Voyara.Application.Abstractions;
using Voyara.Application.Geography.Commands.ActivateCity;
using Voyara.Application.Geography.Commands.CreateCity;
using Voyara.Application.Geography.Commands.DeactivateCity;
using Voyara.Application.Geography.Commands.UpdateCity;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Repositories.Geography;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Geography;

public sealed class CitiesHandlersTests
{
    [Fact]
    public async Task CreateCity_ShouldReturnNotFound_WhenCountryMissing()
    {
        var repo = new FakeCountryRepository();
        var uow = new FakeUnitOfWork();
        var handler = new CreateCityCommandHandler(repo, uow);

        var result = await handler.Handle(
            new CreateCityCommand(99, 30.0444, 31.2357),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal(0, uow.SaveCalls);
    }

    [Fact]
    public async Task CreateCity_ShouldAddCityToCountry_WhenCountryExists()
    {
        var country = Country.Create("EG", "EGP", "Africa/Cairo");
        var repo = new FakeCountryRepository(country);
        var uow = new FakeUnitOfWork();
        var handler = new CreateCityCommandHandler(repo, uow);

        var result = await handler.Handle(
            new CreateCityCommand(country.Id, 30.0444, 31.2357),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Single(country.Cities);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task UpdateCity_ShouldRelocateCity_WhenFound()
    {
        var country = Country.Create("EG", "EGP", "Africa/Cairo");
        var city = country.AddCity(30.0, 31.0);
        var repo = new FakeCountryRepository(country);
        var uow = new FakeUnitOfWork();
        var handler = new UpdateCityCommandHandler(repo, uow);

        var result = await handler.Handle(
            new UpdateCityCommand(city.Id, 31.2, 29.9),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(31.2, city.Latitude);
        Assert.Equal(29.9, city.Longitude);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task DeactivateAndActivateCity_ShouldToggleIsActive()
    {
        var country = Country.Create("EG", "EGP", "Africa/Cairo");
        var city = country.AddCity(30.0, 31.0);
        var repo = new FakeCountryRepository(country);
        var uow = new FakeUnitOfWork();

        var deactivate = new DeactivateCityCommandHandler(repo, uow);

        var res1 = await deactivate.Handle(
            new DeactivateCityCommand(city.Id),
            TestContext.Current.CancellationToken);

        Assert.True(res1.IsSuccess);
        Assert.False(city.IsActive);

        var res2 = await deactivate.Handle(
            new DeactivateCityCommand(city.Id),
            TestContext.Current.CancellationToken);

        Assert.True(res2.IsFailure);
        Assert.Equal(ErrorType.Conflict, res2.Error.Type);

        var activate = new ActivateCityCommandHandler(repo, uow);

        var res3 = await activate.Handle(
            new ActivateCityCommand(city.Id),
            TestContext.Current.CancellationToken);

        Assert.True(res3.IsSuccess);
        Assert.True(city.IsActive);
    }

    private sealed class FakeCountryRepository : ICountryRepository
    {
        private readonly List<Country> _countries = new();

        public FakeCountryRepository(params Country[] countries)
            => _countries.AddRange(countries);

        public Task<Country?> GetByCityIdAsync(
            Guid cityId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(
                _countries.FirstOrDefault(c =>
                    c.Cities.Any(city => city.Id == cityId)));

        public Task<IReadOnlyList<Country>> GetAllAsync(
            bool? isActive = null,
            string? search = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Country>>(_countries);

        public Task<Country?> GetByIdWithCitiesAsync(
            int id,
            CancellationToken cancellationToken = default)
            => Task.FromResult(_countries.FirstOrDefault(c => c.Id == id));

        public Task<Country?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
            => Task.FromResult(_countries.FirstOrDefault(c => c.Id == id));

        public Task<bool> ExistsByIsoCodeAsync(
            string isoCode,
            CancellationToken cancellationToken = default)
            => Task.FromResult(
                _countries.Any(c =>
                    string.Equals(
                        c.IsoCode,
                        isoCode.Trim(),
                        StringComparison.OrdinalIgnoreCase)));

        public void Add(Country country) => _countries.Add(country);

        public void Update(Country country) { }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.FromResult(1);
        }

        public Task BeginTransactionAsync(
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task CommitTransactionAsync(
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task RollbackTransactionAsync(
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}

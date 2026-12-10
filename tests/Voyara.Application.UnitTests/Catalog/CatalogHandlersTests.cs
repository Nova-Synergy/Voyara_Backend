
using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Commands.ArchiveDestination;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.Catalog.Commands.PublishDestination;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Geography;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Catalog;

public sealed class CatalogHandlersTests
{
    [Fact]
    public async Task CreateDestination_ShouldRejectInvalidCoordinates()
    {
        var destinationRepository = new FakeDestinationRepository();

        var handler = new CreateDestinationCommandHandler(
            destinationRepository,
            new FakeCategoryRepository(null),
            new FakeCityRepository(null),
            new FakeUnitOfWork());

        var result = await handler.Handle(
            new CreateDestinationCommand(
                "Bad",
                null,
                120.0,
                31.0,
                Guid.NewGuid(),
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Empty(destinationRepository.Items);
    }

    [Fact]
    public async Task PublishAndArchiveDestination_ShouldHandleLifecycleAndMissing()
    {
        var destinationRepository = new FakeDestinationRepository();
        var unitOfWork = new FakeUnitOfWork();

        var category = Category.Create("temple", "temple-icon");
        category.Activate();

        var country = Country.Create("EG", "EGP", "Africa/Cairo");
        country.Activate();

        var city = country.AddCity(25.6872, 32.6396);

        var categoryRepository = new FakeCategoryRepository(category);
        var cityRepository = new FakeCityRepository(city);

        var create = new CreateDestinationCommandHandler(
            destinationRepository,
            categoryRepository,
            cityRepository,
            unitOfWork);

        var created = await create.Handle(
            new CreateDestinationCommand(
                "Karnak",
                "Temple",
                25.7188,
                32.6573,
                city.Id,
                category.Id),
            CancellationToken.None);

        Assert.True(created.IsSuccess);

        var publish = new PublishDestinationCommandHandler(
            destinationRepository,
            unitOfWork);

        var publishResult = await publish.Handle(
            new PublishDestinationCommand(created.Value),
            CancellationToken.None);

        Assert.True(publishResult.IsSuccess);

        var missingPublishResult = await publish.Handle(
            new PublishDestinationCommand(Guid.NewGuid()),
            CancellationToken.None);

        Assert.True(missingPublishResult.IsFailure);

        var archive = new ArchiveDestinationCommandHandler(
            destinationRepository,
            unitOfWork);

        var archiveResult = await archive.Handle(
            new ArchiveDestinationCommand(created.Value),
            CancellationToken.None);

        Assert.True(archiveResult.IsSuccess);
    }

    private sealed class FakeDestinationRepository : IDestinationRepository
    {
        public List<Destination> Items { get; } = new();

        public Task<Destination?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Items.FirstOrDefault(destination => destination.Id == id));
        }

        public Task<IReadOnlyList<Destination>> SearchAsync(
            DestinationSearchCriteria criteria,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Destination>>(
                Items.Skip(skip).Take(take).ToArray());
        }

        public Task<int> CountAsync(
            DestinationSearchCriteria criteria,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Items.Count);
        }

        public Task<IReadOnlyList<Destination>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Destination>>(
                Items.Where(destination => ids.Contains(destination.Id)).ToArray());
        }

        public void Add(Destination destination)
        {
            Items.Add(destination);
        }
    }

    private sealed class FakeCategoryRepository : ICategoryRepository
    {
        private readonly Category? _category;

        public FakeCategoryRepository(Category? category)
        {
            _category = category;
        }

        public Task<Category?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _category?.Id == id ? _category : null);
        }

        public Task<IReadOnlyList<Category>> GetAllAsync(
            bool? isActive = null,
            string? search = null,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<Category> categories =
                _category is null
                    ? Enumerable.Empty<Category>()
                    : new[] { _category };

            if (isActive.HasValue)
                categories = categories.Where(category => category.IsActive == isActive.Value);

            if (!string.IsNullOrWhiteSpace(search))
                categories = categories.Where(category =>
                    category.Code.Contains(search, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult<IReadOnlyList<Category>>(
                categories.ToArray());
        }

        public Task<IReadOnlyList<Category>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Category>>(
                _category is null
                    ? Array.Empty<Category>()
                    : new[] { _category });
        }

        public Task<bool> ExistsByCodeAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _category?.Code == code);
        }

        public void Add(Category category)
        {
            throw new NotImplementedException();
        }

        public void Remove(Category category)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class FakeCityRepository : ICityRepository
    {
        private readonly City? _city;

        public FakeCityRepository(City? city)
        {
            _city = city;
        }

        public Task<City?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _city?.Id == id ? _city : null);
        }

        public Task<IReadOnlyList<City>> GetAllAsync(
            int? countryId = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default)
        {
            if (_city is null)
                return Task.FromResult<IReadOnlyList<City>>(
                    Array.Empty<City>());

            if (countryId.HasValue && _city.CountryId != countryId.Value)
                return Task.FromResult<IReadOnlyList<City>>(
                    Array.Empty<City>());

            if (isActive.HasValue && _city.IsActive != isActive.Value)
                return Task.FromResult<IReadOnlyList<City>>(
                    Array.Empty<City>());

            return Task.FromResult<IReadOnlyList<City>>(
                new[] { _city });
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(1);
        }

        public Task BeginTransactionAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task CommitTransactionAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}


using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Commands.ArchiveDestination;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.Catalog.Commands.PublishDestination;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Geography;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Catalog;

public sealed class CatalogHandlersTests
{
    [Fact]
    public async Task CreateDestination_ShouldRejectInvalidCoordinates()
    {
        var category = Category.Create("museum", "icon");
        category.Activate();
        var country = Country.Create("EG", "EGP", "Africa/Cairo");
        var city = country.AddCity(25.7188, 32.6573);
        var destinationRepository = new FakeDestinationRepository();
        var handler = new CreateDestinationCommandHandler(
            destinationRepository,
            new FakeCategoryRepository(category),
            new FakeCityRepository(city),
            new FakeUnitOfWork());
        var result = await handler.Handle(
            new CreateDestinationCommand(city.Id, category.Id, 60, "en", "Bad", null, null, 120.0, 31.0),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Empty(destinationRepository.Items);
    }

    [Fact]
    public async Task PublishAndArchiveDestination_ShouldHandleLifecycleAndMissing()
    {
        var destinationRepository = new FakeDestinationRepository();
        var category = Category.Create("temple", "icon");
        category.Activate();
        var country = Country.Create("EG", "EGP", "Africa/Cairo");
        var city = country.AddCity(25.7188, 32.6573);
        var unitOfWork = new FakeUnitOfWork();
        var create = new CreateDestinationCommandHandler(
            destinationRepository,
            new FakeCategoryRepository(category),
            new FakeCityRepository(city),
            unitOfWork);
        var created = await create.Handle(
            new CreateDestinationCommand(city.Id, category.Id, 90, "en", "Karnak", "Temple", null, 25.7188, 32.6573),
            TestContext.Current.CancellationToken);
        Assert.True(created.IsSuccess);

        var publish = new PublishDestinationCommandHandler(
            destinationRepository,
            unitOfWork);

        var publishResult = await publish.Handle(
            new PublishDestinationCommand(created.Value),
            TestContext.Current.CancellationToken);

        Assert.True(publishResult.IsSuccess);

        var missingPublishResult = await publish.Handle(
            new PublishDestinationCommand(Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        Assert.True(missingPublishResult.IsFailure);

        var archive = new ArchiveDestinationCommandHandler(
            destinationRepository,
            unitOfWork);

        var archiveResult = await archive.Handle(
            new ArchiveDestinationCommand(created.Value),
            TestContext.Current.CancellationToken);

        Assert.True(archiveResult.IsSuccess);
    }

    private sealed class FakeDestinationRepository : IDestinationRepository
    {
        private readonly List<Destination> _items = new();
        public IReadOnlyList<Destination> Items => _items;
        public Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(d => d.Id == id));
        public Task<IReadOnlyList<Destination>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Destination>>(_items.Where(d => ids.Contains(d.Id)).ToList());
        public Task<IReadOnlyList<Destination>> SearchAsync(string? searchTerm, DestinationStatus? status, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Destination>>(_items);
        public Task<IReadOnlyList<Destination>> SearchAsync(DestinationSearchCriteria criteria, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Destination>>(_items);
        public Task<int> CountAsync(string? searchTerm, DestinationStatus? status, CancellationToken cancellationToken = default) => Task.FromResult(_items.Count);
        public Task<int> CountAsync(DestinationSearchCriteria criteria, CancellationToken cancellationToken = default) => Task.FromResult(_items.Count);
        public void Add(Destination destination) => _items.Add(destination);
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

    private sealed class FakeCategoryRepository(params Category[] categories) : ICategoryRepository
    {
        private readonly List<Category> _categories = categories.ToList();
        public Task<IReadOnlyList<Category>> GetAllAsync(bool? isActive = null, string? search = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Category>>(_categories);
        public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_categories.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Category>>(_categories);
        public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult(_categories.Any(c => c.Code == code));
        public void Add(Category category) => _categories.Add(category);
        public void Remove(Category category) => _categories.Remove(category);
    }

    private sealed class FakeCityRepository(params City[] cities) : ICityRepository
    {
        private readonly List<City> _cities = cities.ToList();
        public Task<IReadOnlyList<City>> GetAllAsync(int? countryId = null, bool? isActive = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<City>>(_cities);
        public Task<City?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_cities.FirstOrDefault(c => c.Id == id));
        public Task<City?> GetByIdWithCountryAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_cities.FirstOrDefault(c => c.Id == id));
        public Task<bool> ExistsAsync(Guid cityId, CancellationToken cancellationToken = default) => Task.FromResult(_cities.Any(c => c.Id == cityId));
    }
}

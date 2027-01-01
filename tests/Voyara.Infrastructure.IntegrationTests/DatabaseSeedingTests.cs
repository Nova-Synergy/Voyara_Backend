using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Voyara.Infrastructure.Persistence;
using Voyara.Infrastructure.Seeding;
using Xunit;

namespace Voyara.Infrastructure.IntegrationTests;

public sealed class JsonSeedDataLoaderTests
{
    private readonly JsonSeedDataLoader _loader = new(
        Path.Combine(AppContext.BaseDirectory, "missing-seed-data"),
        NullLogger<JsonSeedDataLoader>.Instance);

    [Fact]
    public void DeserializeReadsTypedRecordsAndRejectsUnknownProperties()
    {
        var records = _loader.Deserialize<TestSeedRecord>(
            """[{"name":"Cairo"}]""",
            "test/records.json");

        Assert.Single(records);
        Assert.Equal("Cairo", records[0].Name);
        Assert.Throws<InvalidDataException>(() =>
            _loader.Deserialize<TestSeedRecord>(
                """[{"name":"Cairo","unexpected":true}]""",
                "test/records.json"));
    }

    [Fact]
    public void DeserializeReportsMalformedOrIncompleteJson()
    {
        Assert.Throws<InvalidDataException>(() =>
            _loader.Deserialize<TestSeedRecord>("[", "test/records.json"));
        Assert.Throws<InvalidDataException>(() =>
            _loader.Deserialize<TestSeedRecord>("""[{"unknown":"value"}]""", "test/records.json"));
    }

    [Fact]
    public async Task LoadAsyncDistinguishesRequiredAndOptionalMissingFiles()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            _loader.LoadAsync<TestSeedRecord>("required.json"));

        Assert.Empty(await _loader.LoadAsync<TestSeedRecord>("optional.json", required: false));
    }

    [Fact]
    public async Task LoadAsyncRejectsPathsOutsideSeedDirectory()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _loader.LoadAsync<TestSeedRecord>(Path.Combine("..", "outside.json")));
    }

    private sealed class TestSeedRecord
    {
        public required string Name { get; init; }
    }
}

public sealed class DatabaseSeederTests
{
    [Fact]
    public async Task SeedAsyncLoadsBundledFilesAndIsIdempotent()
    {
        var options = new DbContextOptionsBuilder<VoyaraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var loader = new JsonSeedDataLoader(
            Path.Combine(AppContext.BaseDirectory, "SeedData"),
            NullLogger<JsonSeedDataLoader>.Instance);
        await using var dbContext = new VoyaraDbContext(options);
        var seeder = new DatabaseSeeder(dbContext,
        [
            new LocalizationSeedModule(loader, NullLogger<LocalizationSeedModule>.Instance),
            new GeographySeedModule(loader, NullLogger<GeographySeedModule>.Instance),
            new CatalogSeedModule(loader, NullLogger<CatalogSeedModule>.Instance)
        ], NullLogger<DatabaseSeeder>.Instance);

        await seeder.SeedAsync();

        Assert.Equal(3, await dbContext.Countries.CountAsync());
        Assert.Equal(30, await dbContext.Cities.CountAsync());
        Assert.Equal(4, await dbContext.Categories.CountAsync());
        Assert.Equal(4, await dbContext.Destinations.CountAsync());
        var destination = await dbContext.Destinations
            .Include(item => item.City)
                .ThenInclude(city => city.Country)
            .Include(item => item.Category)
            .Include(item => item.Translations)
            .Include(item => item.Images)
            .SingleAsync(item => item.Id == Guid.Parse("33000000-0000-4000-8000-000000000001"));
        Assert.Equal("EG", destination.City.Country.IsoCode);
        Assert.Equal("historical", destination.Category.Code);
        Assert.Equal(2, destination.Translations.Count);
        Assert.NotEmpty(destination.Images);

        foreach (var image in destination.Images.ToList())
        {
            destination.RemoveImage(image.Id);
        }

        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        await seeder.SeedAsync(TestContext.Current.CancellationToken);

        Assert.Equal(4, await dbContext.Destinations.CountAsync());
        Assert.Equal(3, await dbContext.Countries.CountAsync());
        var backfilledDestination = await dbContext.Destinations
            .Include(item => item.Images)
            .SingleAsync(item => item.Id == Guid.Parse("33000000-0000-4000-8000-000000000001"));
        Assert.NotEmpty(backfilledDestination.Images);

        var staleCover = backfilledDestination.Images.Single(image => !image.IsCover);
        backfilledDestination.SetCoverImage(staleCover.Id);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        await seeder.SeedAsync(TestContext.Current.CancellationToken);

        var correctedCover = await dbContext.Destinations
            .Include(item => item.Images)
            .SingleAsync(item => item.Id == Guid.Parse("33000000-0000-4000-8000-000000000001"));
        Assert.Equal(
            "https://images.unsplash.com/photo-1568322445389-f64ac2515020",
            correctedCover.Images.Single(image => image.IsCover).Url);
    }

    [Fact]
    public async Task SeedAsyncExecutesModulesByDependencyOrder()
    {
        var executed = new List<string>();
        await using var dbContext = new VoyaraDbContext(
            new DbContextOptionsBuilder<VoyaraDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
        var seeder = new DatabaseSeeder(
            dbContext,
            [
                new RecordingSeedModule("Catalog", 30, executed),
                new RecordingSeedModule("Geography", 20, executed),
                new RecordingSeedModule("Localization", 10, executed)
            ],
            NullLogger<DatabaseSeeder>.Instance);

        await seeder.SeedAsync();

        Assert.Equal(["Localization", "Geography", "Catalog"], executed);
    }

    [Fact]
    public async Task SeedAsyncPropagatesModuleFailures()
    {
        await using var dbContext = new VoyaraDbContext(
            new DbContextOptionsBuilder<VoyaraDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
        var seeder = new DatabaseSeeder(
            dbContext,
            [new FailingSeedModule()],
            NullLogger<DatabaseSeeder>.Instance);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.SeedAsync());

        Assert.Equal("Module failure.", exception.Message);
    }

    private sealed class RecordingSeedModule(
        string name,
        int order,
        ICollection<string> executed) : IDatabaseSeedModule
    {
        public string Name => name;
        public int Order => order;

        public Task<SeedModuleResult> SeedAsync(
            VoyaraDbContext dbContext,
            CancellationToken cancellationToken = default)
        {
            executed.Add(name);
            return Task.FromResult(new SeedModuleResult(1, 0));
        }
    }

    private sealed class FailingSeedModule : IDatabaseSeedModule
    {
        public string Name => "Failure";
        public int Order => 1;

        public Task<SeedModuleResult> SeedAsync(
            VoyaraDbContext dbContext,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Module failure.");
    }
}

[Collection("OutboxSqlServer")]
public sealed class DatabaseSeedingSqlServerTests(OutboxSqlFixture fixture)
{
    [Fact]
    public async Task SeedAsyncPersistsRelatedCatalogRecordsAndIsIdempotent()
    {
        if (!fixture.Available)
        {
            return;
        }

        var options = new DbContextOptionsBuilder<VoyaraDbContext>()
            .UseSqlServer(fixture.ConnectionString, sql => sql.UseNetTopologySuite())
            .Options;
        var loader = new JsonSeedDataLoader(
            Path.Combine(AppContext.BaseDirectory, "SeedData"),
            NullLogger<JsonSeedDataLoader>.Instance);

        await using var context = new VoyaraDbContext(options);
        var seeder = new DatabaseSeeder(context,
        [
            new LocalizationSeedModule(loader, NullLogger<LocalizationSeedModule>.Instance),
            new GeographySeedModule(loader, NullLogger<GeographySeedModule>.Instance),
            new CatalogSeedModule(loader, NullLogger<CatalogSeedModule>.Instance)
        ], NullLogger<DatabaseSeeder>.Instance);

        await seeder.SeedAsync();
        var firstCount = await context.Destinations.CountAsync();
        var seededDestination = await context.Destinations
            .Include(destination => destination.City)
            .Include(destination => destination.Category)
            .Include(destination => destination.Translations)
            .Include(destination => destination.Images)
            .SingleAsync(destination => destination.Id == Guid.Parse("33000000-0000-4000-8000-000000000001"));

        Assert.Equal("historical", seededDestination.Category.Code);
        Assert.Equal(2, seededDestination.Translations.Count);
        Assert.Equal("Giza Pyramids", seededDestination.Translations.Single(item => item.LanguageCode == "en").Name);
        Assert.NotEmpty(seededDestination.Images);

        await seeder.SeedAsync();

        Assert.Equal(firstCount, await context.Destinations.CountAsync());
    }
}

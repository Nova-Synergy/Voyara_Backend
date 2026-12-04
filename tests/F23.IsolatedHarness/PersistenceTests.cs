using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;
using Voyara.Infrastructure.Persistence;
using Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency;
using Xunit;

namespace F23.IsolatedHarness;

public sealed class PersistenceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public PersistenceTests()
    {
        _connection.Open();
        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private VoyaraDbContext NewContext() =>
        new(new DbContextOptionsBuilder<VoyaraDbContext>().UseSqlite(_connection).Options);

    [Fact]
    public async Task Safety_guide_steps_round_trip_in_order_and_edits_are_detected()
    {
        var guide = SafetyGuide.Create("Scams", ["First", "Second", "عربي"]);
        await using (var w = NewContext()) { new SafetyGuideRepository(w).Add(guide); await w.SaveChangesAsync(); }

        await using (var u = NewContext())
        {
            var loaded = (await new SafetyGuideRepository(u).GetByIdAsync(guide.Id))!;
            Assert.Equal(["First", "Second", "عربي"], loaded.Steps);
            loaded.Update("Scams v2", ["Only"]);
            await u.SaveChangesAsync();
        }

        await using var r = NewContext();
        var after = (await new SafetyGuideRepository(r).GetByIdAsync(guide.Id))!;
        Assert.Equal("Scams v2", after.Title);
        Assert.Equal(["Only"], after.Steps);
    }

    [Fact]
    public async Task Guides_list_pages_filters_and_hides_soft_deleted()
    {
        await using (var w = NewContext())
        {
            var repo = new SafetyGuideRepository(w);
            var deleted = SafetyGuide.Create("Zeta deleted", ["x"]);
            repo.Add(SafetyGuide.Create("Alpha", ["x"]));
            repo.Add(SafetyGuide.Create("Beta", ["x"]));
            repo.Add(deleted);
            await w.SaveChangesAsync();
            deleted.IsDeleted = true;
            await w.SaveChangesAsync();
        }

        await using var r = NewContext();
        var repoR = new SafetyGuideRepository(r);
        var (items, total) = await repoR.ListAsync(null, 1, 1);
        Assert.Equal(2, total);
        Assert.Equal("Alpha", Assert.Single(items).Title);
        Assert.Single((await repoR.ListAsync("Bet", 1, 10)).Items);
        Assert.Equal(2, (await repoR.ListAllAsync()).Count);
    }

    [Fact]
    public async Task Embassies_filter_by_host_country_and_nationality()
    {
        await using (var w = NewContext())
        {
            var repo = new EmbassyContactRepository(w);
            repo.Add(EmbassyContact.Create("US in EG", "eg", "us", "+1", "Cairo"));
            repo.Add(EmbassyContact.Create("UK in EG", "EG", "GB", "+2"));
            repo.Add(EmbassyContact.Create("US in FR", "FR", "US", "+3"));
            await w.SaveChangesAsync();
        }

        await using var r = NewContext();
        var repoR = new EmbassyContactRepository(r);
        Assert.Equal(2, (await repoR.ListByHostCountryAsync("EG", null)).Count);
        Assert.Equal("US in EG", Assert.Single(await repoR.ListByHostCountryAsync("EG", "US")).Name);
        Assert.Equal(2, (await repoR.ListAsync(null, "US", 1, 10)).TotalCount);
    }

    [Fact]
    public async Task Emergency_contacts_round_trip_with_scope_and_list_by_scopes()
    {
        var destId = Guid.NewGuid();
        await using (var w = NewContext())
        {
            var repo = new EmergencyContactRepository(w);
            repo.Add(EmergencyContact.Create(EmergencyType.Police, RuleScope.ForCountry(3).Value, "Police", "122"));
            repo.Add(EmergencyContact.Create(EmergencyType.Ambulance, RuleScope.ForCity(7).Value, "Ambulance", "123", "24h"));
            repo.Add(EmergencyContact.Create(EmergencyType.TouristPolice, RuleScope.ForDestination(destId).Value, "Tourist police", "126"));
            repo.Add(EmergencyContact.Create(EmergencyType.Fire, RuleScope.ForCity(8).Value, "Other city", "180"));
            // Same target text, different scope type, must not match.
            repo.Add(EmergencyContact.Create(EmergencyType.Fire, RuleScope.ForCountry(7).Value, "Country 7", "180"));
            await w.SaveChangesAsync();
        }

        await using var r = NewContext();
        var repoR = new EmergencyContactRepository(r);
        var scopes = new[] { RuleScope.ForDestination(destId).Value, RuleScope.ForCity(7).Value, RuleScope.ForCountry(3).Value };
        var found = await repoR.ListByScopesAsync(scopes);
        Assert.Equal(["Ambulance", "Police", "Tourist police"], found.Select(c => c.Name).OrderBy(n => n));
        Assert.Equal("24h", found.Single(c => c.Name == "Ambulance").Notes);

        var (items, total) = await repoR.ListAsync(null, ScopeType.City, "8", 1, 10);
        Assert.Equal(1, total);
        Assert.Equal("Other city", items[0].Name);
        Assert.Equal(EmergencyType.Fire, (await repoR.ListAsync(EmergencyType.Fire, null, null, 1, 10)).Items[0].Type);
    }

    [Fact]
    public async Task Soft_deleted_emergency_contacts_disappear_from_reads()
    {
        var c = EmergencyContact.Create(EmergencyType.Police, RuleScope.ForCity(7).Value, "P", "122");
        await using (var w = NewContext()) { new EmergencyContactRepository(w).Add(c); await w.SaveChangesAsync(); }
        await using (var u = NewContext())
        {
            (await new EmergencyContactRepository(u).GetByIdAsync(c.Id))!.IsDeleted = true;
            await u.SaveChangesAsync();
        }

        await using var r = NewContext();
        Assert.Null(await new EmergencyContactRepository(r).GetByIdAsync(c.Id));
        Assert.Empty(await new EmergencyContactRepository(r).ListByScopesAsync([RuleScope.ForCity(7).Value]));
    }

    [Fact]
    public void SqlServer_create_script_has_the_expected_tables_columns_and_indexes_without_geometry()
    {
        var options = new DbContextOptionsBuilder<VoyaraDbContext>()
            .UseSqlServer("Server=.;Database=x;Trusted_Connection=True;TrustServerCertificate=True").Options;
        using var context = new VoyaraDbContext(options);
        var script = context.Database.GenerateCreateScript();

        Assert.Contains("CREATE TABLE [safety_guides]", script);
        Assert.Contains("CREATE TABLE [embassy_contacts]", script);
        Assert.Contains("CREATE TABLE [emergency_contacts]", script);
        Assert.Contains("[Steps] nvarchar(max) NOT NULL", script);
        Assert.Contains("[Scope] nvarchar(20) NOT NULL", script);
        Assert.Contains("[ScopeId] nvarchar(50) NOT NULL", script);
        Assert.Contains("[PhoneNumber] nvarchar(30) NOT NULL", script);
        Assert.Contains("CREATE INDEX [IX_emergency_contacts_Scope_ScopeId]", script);
        Assert.Contains("CREATE INDEX [IX_embassy_contacts_HostCountryCode_RepresentedNationalityCode]", script);
        Assert.DoesNotContain("geometry", script, StringComparison.OrdinalIgnoreCase);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "f23-sqlserver-script.sql"), script);
    }
}

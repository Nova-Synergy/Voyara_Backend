using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Voyara.Application.CultureRules;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;
using Voyara.Infrastructure.Persistence;
using Voyara.Infrastructure.Persistence.Repositories.Culture_Rules;
using Xunit;

namespace F22.IsolatedHarness;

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

    private static LocalRule NewRule(RuleType type, RuleScope scope, string lang = "en", string title = "T", bool official = false)
        => LocalRule.Create(type, scope, official, official ? "src" : null,
            LocalRuleTranslation.Create(lang, title, "Content").Value).Value;

    [Fact]
    public async Task Rule_with_scope_and_translations_round_trips()
    {
        var rule = NewRule(RuleType.Religious, RuleScope.ForCity(7).Value);
        rule.AddTranslation(LocalRuleTranslation.Create("ar", "عنوان", "نص").Value);
        await using (var write = NewContext())
        {
            new LocalRuleRepository(write).Add(rule);
            await write.SaveChangesAsync();
        }

        await using var read = NewContext();
        var loaded = await new LocalRuleRepository(read).GetByIdAsync(rule.Id);
        Assert.NotNull(loaded);
        Assert.Equal(ScopeType.City, loaded!.Scope.Type);
        Assert.Equal("7", loaded.Scope.TargetId);
        Assert.Equal(2, loaded.Translations.Count);
    }

    [Fact]
    public async Task ReplaceTranslation_is_persisted_as_an_update()
    {
        var rule = NewRule(RuleType.Religious, RuleScope.ForCity(7).Value);
        await using (var write = NewContext())
        {
            new LocalRuleRepository(write).Add(rule);
            await write.SaveChangesAsync();
        }

        await using (var update = NewContext())
        {
            var loaded = (await new LocalRuleRepository(update).GetByIdAsync(rule.Id))!;
            var result = loaded.ReplaceTranslation(LocalRuleTranslation.Create("en", "Changed", "New content").Value);
            Assert.True(result.IsSuccess);
            await update.SaveChangesAsync();
        }

        await using var read = NewContext();
        var after = (await new LocalRuleRepository(read).GetByIdAsync(rule.Id))!;
        Assert.Equal("Changed", Assert.Single(after.Translations).Title);
    }

    [Fact]
    public async Task AddTranslation_and_RemoveTranslation_are_persisted()
    {
        var rule = NewRule(RuleType.Religious, RuleScope.ForCity(7).Value);
        await using (var write = NewContext())
        {
            new LocalRuleRepository(write).Add(rule);
            await write.SaveChangesAsync();
        }

        await using (var update = NewContext())
        {
            var loaded = (await new LocalRuleRepository(update).GetByIdAsync(rule.Id))!;
            loaded.AddTranslation(LocalRuleTranslation.Create("ar", "عنوان", "نص").Value);
            await update.SaveChangesAsync();
        }

        await using (var update = NewContext())
        {
            var loaded = (await new LocalRuleRepository(update).GetByIdAsync(rule.Id))!;
            Assert.Equal(2, loaded.Translations.Count);
            Assert.True(loaded.RemoveTranslation("en").IsSuccess);
            await update.SaveChangesAsync();
        }

        await using var read = NewContext();
        var after = (await new LocalRuleRepository(read).GetByIdAsync(rule.Id))!;
        Assert.Equal("ar", Assert.Single(after.Translations).LanguageCode);
    }

    [Fact]
    public async Task Soft_deleted_rules_disappear_from_reads()
    {
        var rule = NewRule(RuleType.LocalLaw, RuleScope.ForCountry(3).Value);
        await using (var write = NewContext())
        {
            new LocalRuleRepository(write).Add(rule);
            await write.SaveChangesAsync();
        }

        await using (var update = NewContext())
        {
            (await new LocalRuleRepository(update).GetByIdAsync(rule.Id))!.IsDeleted = true;
            await update.SaveChangesAsync();
        }

        await using var read = NewContext();
        Assert.Null(await new LocalRuleRepository(read).GetByIdAsync(rule.Id));
        var (items, total) = await new LocalRuleReader(read).ListAsync(
            new LocalRuleFilter(RuleKinds.TypesOf(RuleKind.LocalRules), null, null, null, 1, 10));
        Assert.Empty(items);
        Assert.Equal(0, total);
    }

    [Fact]
    public async Task ListByScopes_returns_only_rules_of_the_given_scopes()
    {
        var destination = Guid.NewGuid();
        await using (var write = NewContext())
        {
            var repo = new LocalRuleRepository(write);
            repo.Add(NewRule(RuleType.Religious, RuleScope.ForCountry(3).Value));
            repo.Add(NewRule(RuleType.DressCode, RuleScope.ForCity(7).Value));
            repo.Add(NewRule(RuleType.LocalLaw, RuleScope.ForDestination(destination).Value));
            repo.Add(NewRule(RuleType.Safety, RuleScope.ForCity(8).Value));
            repo.Add(NewRule(RuleType.Safety, RuleScope.ForDestination(Guid.NewGuid()).Value));
            await write.SaveChangesAsync();
        }

        await using var read = NewContext();
        var result = await new LocalRuleRepository(read).ListByScopesAsync(
            [RuleScope.ForCountry(3).Value, RuleScope.ForCity(7).Value, RuleScope.ForDestination(destination).Value]);
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task Reader_filters_by_kind_scope_official_and_pages()
    {
        await using (var write = NewContext())
        {
            var repo = new LocalRuleRepository(write);
            for (var i = 0; i < 5; i++)
            {
                repo.Add(NewRule(RuleType.Religious, RuleScope.ForCity(7).Value, title: "c" + i));
            }

            repo.Add(NewRule(RuleType.Behavior, RuleScope.ForCountry(3).Value, official: true));
            repo.Add(NewRule(RuleType.DressCode, RuleScope.ForCity(7).Value));
            await write.SaveChangesAsync();
        }

        await using var read = NewContext();
        var reader = new LocalRuleReader(read);

        var culture = RuleKinds.TypesOf(RuleKind.Culture);
        var (all, total) = await reader.ListAsync(new(culture, null, null, null, 1, 100));
        Assert.Equal(6, total);
        Assert.DoesNotContain(all, r => r.Type == RuleType.DressCode);

        var (page2, total2) = await reader.ListAsync(new(culture, null, null, null, 2, 4));
        Assert.Equal(6, total2);
        Assert.Equal(2, page2.Count);

        var (city, _) = await reader.ListAsync(new(culture, ScopeType.City, "7", null, 1, 100));
        Assert.Equal(5, city.Count);

        var (official, _) = await reader.ListAsync(new(culture, null, null, true, 1, 100));
        Assert.Equal(RuleType.Behavior, Assert.Single(official).Type);

        var (one, _) = await reader.ListAsync(new([RuleType.Behavior], null, null, null, 1, 100));
        Assert.Single(one);
    }

    [Fact]
    public void SqlServer_create_script_has_the_expected_tables_columns_and_index_without_geometry()
    {
        var options = new DbContextOptionsBuilder<VoyaraDbContext>()
            .UseSqlServer("Server=.;Database=x;Trusted_Connection=True;TrustServerCertificate=True").Options;
        using var context = new VoyaraDbContext(options);
        var script = context.Database.GenerateCreateScript();

        Assert.Contains("CREATE TABLE [local_rules]", script);
        Assert.Contains("CREATE TABLE [local_rule_translations]", script);
        Assert.Contains("[Scope] nvarchar(20) NOT NULL", script);
        Assert.Contains("[ScopeId] nvarchar(50) NOT NULL", script);
        Assert.Contains("[Source] nvarchar(500) NOT NULL", script);
        Assert.Contains("[Content] nvarchar(4000) NOT NULL", script);
        Assert.Contains("PRIMARY KEY ([LocalRuleId], [LanguageCode])", script);
        Assert.Contains("CREATE INDEX [IX_local_rules_Scope_ScopeId]", script);
        Assert.DoesNotContain("geometry", script, StringComparison.OrdinalIgnoreCase);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "f22-sqlserver-script.sql"), script);
    }
}

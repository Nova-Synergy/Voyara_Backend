
using Voyara.Application.Abstractions;
using Voyara.Application.CultureRules;
using Voyara.Application.CultureRules.Commands;
using Voyara.Application.CultureRules.Queries;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Culture_Rules;
using Xunit;

namespace Voyara.Application.UnitTests.CultureRules;

public sealed class CultureRulesTests
{
    private const string CityId = "11111111-1111-4111-8111-111111111111";
    private const string OtherCityId = "22222222-2222-4222-8222-222222222222";

    private sealed class FakeRepository : ILocalRuleRepository
    {
        public List<LocalRule> Rules { get; } = [];

        public Task<LocalRule?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Rules.FirstOrDefault(r => r.Id == id && !r.IsDeleted));

        public Task<IReadOnlyList<LocalRule>> ListByScopesAsync(
            IReadOnlyCollection<RuleScope> scopes,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<LocalRule>>(
                Rules.Where(r =>
                    !r.IsDeleted &&
                    scopes.Any(s =>
                        s.Type == r.Scope.Type &&
                        s.TargetId == r.Scope.TargetId))
                .ToList());

        public void Add(LocalRule rule) => Rules.Add(rule);
    }

    private sealed class FakeLookup : IRuleScopeLookup
    {
        public Guid DestinationId { get; } = Guid.NewGuid();
        public Guid CityId { get; } = Guid.Parse(CultureRulesTests.CityId);
        public bool Published { get; set; } = true;
        public bool Exists { get; set; } = true;

        public Task<bool> ExistsAsync(
            RuleScope scope,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Exists);

        public Task<DestinationScopeInfo?> GetDestinationAsync(
            Guid destinationId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<DestinationScopeInfo?>(
                destinationId == DestinationId
                    ? new DestinationScopeInfo(DestinationId, CityId, 3, Published)
                    : null);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Saves { get; private set; }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            Saves++;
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

    private sealed class FakeCache : ICacheService
    {
        public List<string> RemovedTags { get; } = [];

        public Task<T?> GetAsync<T>(
            string key,
            CancellationToken cancellationToken = default)
            => Task.FromResult<T?>(default);

        public Task SetAsync(
            string key,
            object value,
            TimeSpan? expiration = null,
            IEnumerable<string>? tags = null,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task RemoveAsync(
            string key,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task RemoveByTagAsync(
            string tag,
            CancellationToken cancellationToken = default)
        {
            RemovedTags.Add(tag);
            return Task.CompletedTask;
        }
    }

    private readonly FakeRepository _repo = new();
    private readonly FakeLookup _lookup = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeCache _cache = new();

    // CA1822: Marked static because it does not access instance data.
    private static CreateLocalRuleCommand Create(
        RuleKind kind = RuleKind.Culture,
        RuleType type = RuleType.Religious,
        ScopeType scope = ScopeType.City,
        string scopeId = CityId,
        bool official = false,
        string? source = null,
        string lang = "en")
        => new(kind, type, scope, scopeId, official, source, lang, "Title", "Content");

    private async Task<Guid> Seed(CreateLocalRuleCommand command)
    {
        var result = await new CreateLocalRuleCommandHandler(
            _repo, _lookup, _uow, _cache).Handle(command, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.ToString() : "");

        return result.Value;
    }

    [Fact]
    public async Task Create_stores_rule_saves_and_invalidates_cache()
    {
        var id = await Seed(Create());

        Assert.Single(_repo.Rules);
        Assert.Equal(id, _repo.Rules[0].Id);
        Assert.Equal(1, _uow.Saves);
        Assert.Contains("culture-rules", _cache.RemovedTags);
    }

    [Fact]
    public async Task Create_rejects_type_that_is_not_in_the_kind()
    {
        var result = await new CreateLocalRuleCommandHandler(
            _repo, _lookup, _uow, _cache)
            .Handle(Create(RuleKind.Customs, RuleType.Religious), TestContext.Current.CancellationToken);

        Assert.Equal("LocalRule.TypeNotInKind", result.Error.Code);
        Assert.Empty(_repo.Rules);
    }

    [Theory]
    [InlineData(ScopeType.City, "abc")]
    [InlineData(ScopeType.Country, "0")]
    [InlineData(ScopeType.Destination, "7")]
    public async Task Create_rejects_scope_id_that_does_not_fit_the_scope_type(
        ScopeType scope,
        string id)
    {
        var result = await new CreateLocalRuleCommandHandler(
            _repo, _lookup, _uow, _cache)
            .Handle(Create(scope: scope, scopeId: id), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Empty(_repo.Rules);
    }

    [Fact]
    public async Task Create_rejects_unknown_scope_target()
    {
        _lookup.Exists = false;

        var result = await new CreateLocalRuleCommandHandler(
            _repo, _lookup, _uow, _cache).Handle(Create(), TestContext.Current.CancellationToken);

        Assert.Equal("LocalRule.ScopeTargetNotFound", result.Error.Code);
    }

    [Fact]
    public async Task Create_official_rule_without_source_is_rejected_by_the_domain()
    {
        var result = await new CreateLocalRuleCommandHandler(
            _repo, _lookup, _uow, _cache)
            .Handle(Create(official: true, source: " "), TestContext.Current.CancellationToken);

        Assert.Equal("LocalRule.OfficialRuleRequiresSource", result.Error.Code);
    }

    [Fact]
    public async Task Update_changes_fields_but_rejects_a_type_of_another_kind()
    {
        var id = await Seed(Create());
        var handler = new UpdateLocalRuleCommandHandler(_repo, _uow, _cache);

        var bad = await handler.Handle(
            new(RuleKind.Culture, id, RuleType.LocalLaw, false, null), TestContext.Current.CancellationToken);

        Assert.Equal("LocalRule.TypeNotInKind", bad.Error.Code);

        var ok = await handler.Handle(
            new(RuleKind.Culture, id, RuleType.Behavior, true, "Ministry"), TestContext.Current.CancellationToken);

        Assert.True(ok.IsSuccess);
        Assert.Equal(RuleType.Behavior, _repo.Rules[0].Type);
        Assert.True(_repo.Rules[0].IsOfficial);
    }

    [Fact]
    public async Task Rule_of_another_kind_is_reported_as_not_found()
    {
        var id = await Seed(Create());

        var result = await new DeleteLocalRuleCommandHandler(
            _repo, _uow, _cache)
            .Handle(new(RuleKind.LocalRules, id), TestContext.Current.CancellationToken);

        Assert.Equal("LocalRule.NotFound", result.Error.Code);
        Assert.False(_repo.Rules[0].IsDeleted);
    }

    [Fact]
    public async Task SetTranslation_adds_then_replaces()
    {
        var id = await Seed(Create());
        var handler = new SetLocalRuleTranslationCommandHandler(_repo, _uow, _cache);

        Assert.True((await handler.Handle(
            new(RuleKind.Culture, id, "ar", "عنوان", "نص"), TestContext.Current.CancellationToken)).IsSuccess);

        Assert.Equal(2, _repo.Rules[0].Translations.Count);

        Assert.True((await handler.Handle(
            new(RuleKind.Culture, id, "AR", "New", "Text"), TestContext.Current.CancellationToken)).IsSuccess);

        Assert.Equal(2, _repo.Rules[0].Translations.Count);

        Assert.Equal(
            "New",
            _repo.Rules[0].Translations.First(
                t => t.LanguageCode.Equals("ar", StringComparison.OrdinalIgnoreCase)).Title);
    }

    [Fact]
    public async Task RemoveTranslation_keeps_the_last_translation()
    {
        var id = await Seed(Create());

        var result = await new RemoveLocalRuleTranslationCommandHandler(
            _repo, _uow, _cache)
            .Handle(new(RuleKind.Culture, id, "en"), TestContext.Current.CancellationToken);

        Assert.Equal("LocalRule.CannotRemoveLastTranslation", result.Error.Code);
    }

    [Fact]
    public async Task Delete_soft_deletes_and_the_rule_is_no_longer_found()
    {
        var id = await Seed(Create());
        var handler = new DeleteLocalRuleCommandHandler(_repo, _uow, _cache);

        Assert.True((await handler.Handle(
            new(RuleKind.Culture, id), TestContext.Current.CancellationToken)).IsSuccess);

        Assert.True(_repo.Rules[0].IsDeleted);

        Assert.Equal(
            "LocalRule.NotFound",
            (await handler.Handle(new(RuleKind.Culture, id), TestContext.Current.CancellationToken)).Error.Code);
    }

    [Fact]
    public async Task MarkReviewed_moves_the_review_date_forward()
    {
        var id = await Seed(Create());
        var before = _repo.Rules[0].LastReviewedAt;

        await Task.Delay(5, TestContext.Current.CancellationToken);

        var result = await new MarkLocalRuleReviewedCommandHandler(
            _repo, _uow, _cache)
            .Handle(new(RuleKind.Culture, id), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.True(_repo.Rules[0].LastReviewedAt > before);
    }

    [Fact]
    public async Task GetById_returns_the_rule_with_its_kind()
    {
        var id = await Seed(Create(RuleKind.Customs, RuleType.DressCode));
        var handler = new GetLocalRuleByIdQueryHandler(_repo);

        var ok = await handler.Handle(new(RuleKind.Customs, id), TestContext.Current.CancellationToken);

        Assert.Equal(RuleKind.Customs, ok.Value.Kind);
        Assert.Equal("City", ok.Value.ScopeType.ToString());

        Assert.True((await handler.Handle(
            new(RuleKind.Culture, id), TestContext.Current.CancellationToken)).IsFailure);
    }

    [Fact]
    public async Task Destination_retrieval_combines_destination_city_and_country_rules_grouped_by_kind()
    {
        await Seed(Create(RuleKind.Culture, RuleType.Religious, ScopeType.Country, "3"));
        await Seed(Create(RuleKind.Customs, RuleType.DressCode, ScopeType.City, CityId));
        await Seed(Create(RuleKind.LocalRules, RuleType.LocalLaw, ScopeType.Destination, _lookup.DestinationId.ToString()));
        await Seed(Create(RuleKind.LocalRules, RuleType.Safety, ScopeType.City, OtherCityId));

        var handler = new GetDestinationCultureRulesQueryHandler(_lookup, _repo);
        var result = await handler.Handle(new(_lookup.DestinationId, "en", null), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Culture);
        Assert.Single(result.Value.Customs);
        Assert.Single(result.Value.LocalRules);
        Assert.Equal(ScopeType.Destination, result.Value.LocalRules[0].Level);

        var onlyCustoms = await handler.Handle(
            new(_lookup.DestinationId, "en", RuleKind.Customs), TestContext.Current.CancellationToken);

        Assert.Empty(onlyCustoms.Value.Culture);
        Assert.Single(onlyCustoms.Value.Customs);
    }

    [Fact]
    public async Task Destination_retrieval_orders_destination_before_city_before_country()
    {
        await Seed(Create(RuleKind.Culture, RuleType.Religious, ScopeType.Country, "3"));
        await Seed(Create(RuleKind.Culture, RuleType.Religious, ScopeType.Destination, _lookup.DestinationId.ToString()));
        await Seed(Create(RuleKind.Culture, RuleType.Religious, ScopeType.City, CityId));

        var result = await new GetDestinationCultureRulesQueryHandler(_lookup, _repo)
            .Handle(new(_lookup.DestinationId, null, null), TestContext.Current.CancellationToken);

        Assert.Equal(
            [ScopeType.Destination, ScopeType.City, ScopeType.Country],
            result.Value.Culture.Select(r => r.Level).ToArray());
    }

    [Fact]
    public async Task Destination_retrieval_picks_language_then_base_language_then_english_then_first()
    {
        var id = await Seed(Create(scope: ScopeType.City, scopeId: CityId, lang: "en"));
        var set = new SetLocalRuleTranslationCommandHandler(_repo, _uow, _cache);

        await set.Handle(new(RuleKind.Culture, id, "ar", "AR", "x"), TestContext.Current.CancellationToken);
        await set.Handle(new(RuleKind.Culture, id, "fr", "FR", "x"), TestContext.Current.CancellationToken);

        var handler = new GetDestinationCultureRulesQueryHandler(_lookup, _repo);

        async Task<string> Lang(string l) =>
            (await handler.Handle(new(_lookup.DestinationId, l, null), TestContext.Current.CancellationToken))
            .Value.Culture[0].LanguageCode;

        Assert.Equal("fr", await Lang("fr"));
        Assert.Equal("ar", await Lang("ar-EG"));
        Assert.Equal("en", await Lang("de"));
    }

    [Fact]
    public async Task Destination_retrieval_falls_back_to_the_first_translation_when_there_is_no_english()
    {
        await Seed(Create(scope: ScopeType.City, scopeId: CityId, lang: "ar"));

        var result = await new GetDestinationCultureRulesQueryHandler(_lookup, _repo)
            .Handle(new(_lookup.DestinationId, "de", null), TestContext.Current.CancellationToken);

        Assert.Equal("ar", result.Value.Culture[0].LanguageCode);
    }

    [Fact]
    public async Task Destination_retrieval_hides_unpublished_and_unknown_destinations()
    {
        var handler = new GetDestinationCultureRulesQueryHandler(_lookup, _repo);

        Assert.Equal(
            "Destination.NotFound",
            (await handler.Handle(new(Guid.NewGuid(), "en", null), TestContext.Current.CancellationToken)).Error.Code);

        _lookup.Published = false;

        Assert.True((await handler.Handle(
            new(_lookup.DestinationId, "en", null), TestContext.Current.CancellationToken)).IsFailure);
    }

    [Fact]
    public void Every_rule_type_belongs_to_exactly_one_kind()
    {
        foreach (var type in Enum.GetValues<RuleType>())
        {
            var kinds = Enum.GetValues<RuleKind>()
                .Where(k => RuleKinds.TypesOf(k).Contains(type))
                .ToList();

            Assert.Single(kinds);
            Assert.Equal(kinds[0], RuleKinds.KindOf(type));
        }
    }

    [Theory]
    [InlineData("culture", true)]
    [InlineData("Customs", true)]
    [InlineData("local-rules", true)]
    [InlineData("rules", false)]
    [InlineData(null, false)]
    public void Route_segment_parsing(string? segment, bool valid)
        => Assert.Equal(valid, RuleKinds.TryParseRoute(segment, out _));

    [Fact]
    public void Validators_reject_bad_input()
    {
        var create = new CreateLocalRuleCommandValidator();

        Assert.True(create.Validate(Create()).IsValid);
        Assert.False(create.Validate(Create(official: true, source: null)).IsValid);
        Assert.False(create.Validate(Create(scopeId: "")).IsValid);
        Assert.False(create.Validate(Create() with { Title = new string('x', 201) }).IsValid);
        Assert.False(create.Validate(Create() with { Content = new string('x', 4001) }).IsValid);
        Assert.False(create.Validate(Create() with { Type = (RuleType)99 }).IsValid);

        var list = new ListLocalRulesQueryValidator();

        Assert.True(list.Validate(
            new ListLocalRulesQuery(RuleKind.Culture, null, null, null, null)).IsValid);

        Assert.False(list.Validate(
            new ListLocalRulesQuery(RuleKind.Culture, null, null, null, null, 0, 20)).IsValid);

        Assert.False(list.Validate(
            new ListLocalRulesQuery(RuleKind.Culture, null, null, null, null, 1, 101)).IsValid);

        Assert.False(list.Validate(
            new ListLocalRulesQuery(RuleKind.Culture, ScopeType.City, null, null, null)).IsValid);
    }
}

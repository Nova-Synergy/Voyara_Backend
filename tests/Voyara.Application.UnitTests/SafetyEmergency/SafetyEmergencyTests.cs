using Voyara.Application.Abstractions;
using Voyara.Application.SafetyEmergency;
using Voyara.Application.SafetyEmergency.Commands;
using Voyara.Application.SafetyEmergency.Queries;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;
using Xunit;

namespace Voyara.Application.UnitTests.SafetyEmergency;

public sealed class SafetyEmergencyTests
{
    private const string CityId = "11111111-1111-4111-8111-111111111111";
    private const string OtherCityId = "22222222-2222-4222-8222-222222222222";

    private sealed class Guides : ISafetyGuideRepository
    {
        public List<SafetyGuide> Items { get; } = [];
        public Task<SafetyGuide?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(g => g.Id == id && !g.IsDeleted));
        public Task<(IReadOnlyList<SafetyGuide> Items, int TotalCount)> ListAsync(string? search, int page, int pageSize, CancellationToken ct = default)
        {
            var q = Items.Where(g => !g.IsDeleted && (search is null || g.Title.Contains(search))).OrderBy(g => g.Title).ToList();
            return Task.FromResult<(IReadOnlyList<SafetyGuide>, int)>((q.Skip((page - 1) * pageSize).Take(pageSize).ToList(), q.Count));
        }
        public Task<IReadOnlyList<SafetyGuide>> ListAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SafetyGuide>>(Items.Where(g => !g.IsDeleted).ToList());
        public void Add(SafetyGuide guide) => Items.Add(guide);
    }

    private sealed class Embassies : IEmbassyContactRepository
    {
        public List<EmbassyContact> Items { get; } = [];
        public Task<EmbassyContact?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(e => e.Id == id && !e.IsDeleted));
        public Task<(IReadOnlyList<EmbassyContact> Items, int TotalCount)> ListAsync(string? host, string? nat, int page, int pageSize, CancellationToken ct = default)
        {
            var q = Items.Where(e => !e.IsDeleted && (host is null || e.HostCountryCode == host) && (nat is null || e.RepresentedNationalityCode == nat)).ToList();
            return Task.FromResult<(IReadOnlyList<EmbassyContact>, int)>((q.Skip((page - 1) * pageSize).Take(pageSize).ToList(), q.Count));
        }
        public Task<IReadOnlyList<EmbassyContact>> ListByHostCountryAsync(string host, string? nat, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<EmbassyContact>>(Items.Where(e => !e.IsDeleted && e.HostCountryCode == host && (nat is null || e.RepresentedNationalityCode == nat)).ToList());
        public void Add(EmbassyContact contact) => Items.Add(contact);
    }

    private sealed class Contacts : IEmergencyContactRepository
    {
        public List<EmergencyContact> Items { get; } = [];
        public Task<EmergencyContact?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(c => c.Id == id && !c.IsDeleted));
        public Task<(IReadOnlyList<EmergencyContact> Items, int TotalCount)> ListAsync(EmergencyType? type, ScopeType? st, string? sid, int page, int pageSize, CancellationToken ct = default)
        {
            var q = Items.Where(c => !c.IsDeleted && (type is null || c.Type == type) && (st is null || (c.Scope.Type == st && c.Scope.TargetId == sid))).ToList();
            return Task.FromResult<(IReadOnlyList<EmergencyContact>, int)>((q.Skip((page - 1) * pageSize).Take(pageSize).ToList(), q.Count));
        }
        public Task<IReadOnlyList<EmergencyContact>> ListByScopesAsync(IReadOnlyCollection<RuleScope> scopes, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<EmergencyContact>>(Items.Where(c => !c.IsDeleted && scopes.Any(s => s.Type == c.Scope.Type && s.TargetId == c.Scope.TargetId)).ToList());
        public void Add(EmergencyContact contact) => Items.Add(contact);
    }

    private sealed class Lookup : ISafetyScopeLookup
    {
        public Guid DestinationId { get; } = Guid.NewGuid();
        public Guid CityId { get; } = Guid.Parse(SafetyEmergencyTests.CityId);
        public bool Published { get; set; } = true;
        public bool Exists { get; set; } = true;
        public Task<bool> ExistsAsync(RuleScope scope, CancellationToken ct = default) => Task.FromResult(Exists);
        public Task<SafetyDestinationInfo?> GetDestinationAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<SafetyDestinationInfo?>(id == DestinationId ? new SafetyDestinationInfo(DestinationId, CityId, 3, "EG", Published) : null);
    }

    private sealed class Uow : IUnitOfWork
    {
        public int Saves { get; private set; }
        public Task<int> SaveChangesAsync(CancellationToken ct = default) { Saves++; return Task.FromResult(1); }
        public Task BeginTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Cache : ICacheService
    {
        public List<string> RemovedTags { get; } = [];
        public Task<T?> GetAsync<T>(string key, CancellationToken ct = default) => Task.FromResult<T?>(default);
        public Task SetAsync(string key, object value, TimeSpan? expiration = null, IEnumerable<string>? tags = null, CancellationToken ct = default) => Task.CompletedTask;
        public Task RemoveAsync(string key, CancellationToken ct = default) => Task.CompletedTask;
        public Task RemoveByTagAsync(string tag, CancellationToken ct = default) { RemovedTags.Add(tag); return Task.CompletedTask; }
    }

    private readonly Guides _guides = new();
    private readonly Embassies _embassies = new();
    private readonly Contacts _contacts = new();
    private readonly Lookup _lookup = new();
    private readonly Uow _uow = new();
    private readonly Cache _cache = new();

    private Task<SharedKernel.Results.Result<Guid>> NewContact(
        ScopeType st = ScopeType.City, string sid = CityId, EmergencyType type = EmergencyType.Police, string name = "Police", string phone = "122")
        => new CreateEmergencyContactCommandHandler(_contacts, _lookup, _uow, _cache)
            .Handle(new(type, st, sid, name, phone, null), TestContext.Current.CancellationToken);

    [Fact]
    public async Task Guide_create_update_delete_save_and_invalidate_cache()
    {
        var create = new CreateSafetyGuideCommandHandler(_guides, _uow, _cache);
        var id = (await create.Handle(new("Scams", [" Use official taxis ", "Keep copies"]), TestContext.Current.CancellationToken)).Value;
        Assert.Equal(["Use official taxis", "Keep copies"], _guides.Items[0].Steps);

        Assert.True((await new UpdateSafetyGuideCommandHandler(_guides, _uow, _cache).Handle(new(id, "Scams 2", ["One"]), TestContext.Current.CancellationToken)).IsSuccess);
        Assert.Equal("Scams 2", _guides.Items[0].Title);

        Assert.True((await new DeleteSafetyGuideCommandHandler(_guides, _uow, _cache).Handle(new(id), TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True(_guides.Items[0].IsDeleted);
        var again = await new DeleteSafetyGuideCommandHandler(_guides, _uow, _cache).Handle(new(id), TestContext.Current.CancellationToken);
        Assert.Equal("SafetyGuide.NotFound", again.Error.Code);
        Assert.Equal(3, _uow.Saves);
        Assert.All(_cache.RemovedTags, t => Assert.Equal("safety-emergency", t));
    }

    [Fact]
    public async Task Embassy_create_normalizes_codes_and_update_keeps_them()
    {
        var id = (await new CreateEmbassyContactCommandHandler(_embassies, _uow, _cache)
            .Handle(new("US Embassy", "eg", "us", "+20 2 2797 3300", null), TestContext.Current.CancellationToken)).Value;
        Assert.Equal("EG", _embassies.Items[0].HostCountryCode);
        Assert.Equal("US", _embassies.Items[0].RepresentedNationalityCode);

        await new UpdateEmbassyContactCommandHandler(_embassies, _uow, _cache).Handle(new(id, "US Embassy Cairo", "+20 2 2797 3301", "Garden City"), TestContext.Current.CancellationToken);
        Assert.Equal("EG", _embassies.Items[0].HostCountryCode);
        Assert.Equal("Garden City", _embassies.Items[0].Address);
    }

    [Fact]
    public async Task Emergency_contact_rejects_bad_scope_id_and_unknown_target()
    {
        Assert.Equal("EmergencyContact.InvalidScopeId", (await NewContact(ScopeType.City, "abc")).Error.Code);
        Assert.Equal("EmergencyContact.InvalidScopeId", (await NewContact(ScopeType.Destination, "7")).Error.Code);
        _lookup.Exists = false;
        Assert.Equal("EmergencyContact.ScopeTargetNotFound", (await NewContact()).Error.Code);
        Assert.Empty(_contacts.Items);
    }

    [Fact]
    public async Task Emergency_contact_update_changes_fields_but_not_scope()
    {
        var id = (await NewContact()).Value;
        var r = await new UpdateEmergencyContactCommandHandler(_contacts, _uow, _cache).Handle(new(id, EmergencyType.Ambulance, "Ambulance", "123", "24h"), TestContext.Current.CancellationToken);
        Assert.True(r.IsSuccess);
        Assert.Equal(EmergencyType.Ambulance, _contacts.Items[0].Type);
        Assert.Equal(ScopeType.City, _contacts.Items[0].Scope.Type);
        Assert.Equal(CityId, _contacts.Items[0].Scope.TargetId);
    }

    [Fact]
    public async Task Destination_safety_combines_levels_destination_first_and_embassies_of_its_country()
    {
        await NewContact(ScopeType.Country, "3", EmergencyType.Police, "Country police", "122");
        await NewContact(ScopeType.City, CityId, EmergencyType.Ambulance, "City ambulance", "123");
        await NewContact(ScopeType.Destination, _lookup.DestinationId.ToString(), EmergencyType.Hospital, "Local hospital", "16123");
        await NewContact(ScopeType.City, OtherCityId, EmergencyType.Fire, "Other city fire", "180");
        _embassies.Items.Add(EmbassyContact.Create("US Embassy", "EG", "US", "+20227973300"));
        _embassies.Items.Add(EmbassyContact.Create("UK Embassy", "EG", "GB", "+20227916000"));
        _embassies.Items.Add(EmbassyContact.Create("US Embassy Paris", "FR", "US", "+33143122222"));
        _guides.Items.Add(SafetyGuide.Create("Scams", ["Be careful"]));

        var handler = new GetDestinationSafetyQueryHandler(_lookup, _contacts, _embassies, _guides);
        var all = (await handler.Handle(new(_lookup.DestinationId, null), TestContext.Current.CancellationToken)).Value;
        Assert.Equal(["Local hospital", "City ambulance", "Country police"], all.EmergencyContacts.Select(c => c.Name));
        Assert.Equal(2, all.Embassies.Count);
        Assert.Single(all.SafetyGuides);
        Assert.Equal("EG", all.CountryCode);

        var us = (await handler.Handle(new(_lookup.DestinationId, "us"), TestContext.Current.CancellationToken)).Value;
        Assert.Equal("US Embassy", Assert.Single(us.Embassies).Name);
    }

    [Fact]
    public async Task Destination_safety_hides_unpublished_and_unknown_destinations()
    {
        var handler = new GetDestinationSafetyQueryHandler(_lookup, _contacts, _embassies, _guides);
        Assert.Equal("Destination.NotFound", (await handler.Handle(new(Guid.NewGuid(), null), TestContext.Current.CancellationToken)).Error.Code);
        _lookup.Published = false;
        Assert.Equal("Destination.NotFound", (await handler.Handle(new(_lookup.DestinationId, null), TestContext.Current.CancellationToken)).Error.Code);
    }

    [Fact]
    public async Task Deleted_contacts_are_not_returned_by_lists()
    {
        var id = (await NewContact()).Value;
        await new DeleteEmergencyContactCommandHandler(_contacts, _uow, _cache).Handle(new(id), TestContext.Current.CancellationToken);
        var list = (await new ListEmergencyContactsQueryHandler(_contacts).Handle(new(null, null, null), TestContext.Current.CancellationToken)).Value;
        Assert.Equal(0, list.TotalCount);
    }

    [Fact]
    public void Validators_check_steps_phone_and_country_codes()
    {
        var guide = new CreateSafetyGuideCommandValidator();
        Assert.False(guide.Validate(new CreateSafetyGuideCommand("T", [])).IsValid);
        Assert.False(guide.Validate(new CreateSafetyGuideCommand("T", ["ok", " "])).IsValid);
        Assert.False(guide.Validate(new CreateSafetyGuideCommand("T", Enumerable.Repeat("s", 51).ToList())).IsValid);
        Assert.True(guide.Validate(new CreateSafetyGuideCommand("T", ["ok"])).IsValid);

        var emb = new CreateEmbassyContactCommandValidator();
        Assert.False(emb.Validate(new CreateEmbassyContactCommand("N", "EGY", "US", "+2022", null)).IsValid);
        Assert.False(emb.Validate(new CreateEmbassyContactCommand("N", "EG", "U1", "+2022", null)).IsValid);
        Assert.True(emb.Validate(new CreateEmbassyContactCommand("N", "EG", "US", "+20 2 2797 3300", null)).IsValid);

        var con = new CreateEmergencyContactCommandValidator();
        Assert.False(con.Validate(new CreateEmergencyContactCommand(EmergencyType.Police, ScopeType.City, "7", "N", "call me", null)).IsValid);
        Assert.False(con.Validate(new CreateEmergencyContactCommand((EmergencyType)99, ScopeType.City, "7", "N", "122", null)).IsValid);
        Assert.True(con.Validate(new CreateEmergencyContactCommand(EmergencyType.Police, ScopeType.City, "7", "N", "122", null)).IsValid);

        var list = new ListEmergencyContactsQueryValidator();
        Assert.False(list.Validate(new ListEmergencyContactsQuery(null, ScopeType.City, null)).IsValid);
        Assert.False(list.Validate(new ListEmergencyContactsQuery(null, null, "7", 0, 10)).IsValid);
    }
}

using Voyara.Application.Abstractions;
using Voyara.Application.CostEstimation.Commands.GenerateCostEstimate;
using Voyara.Application.CostEstimation.Queries.ConvertCostBreakdown;
using Voyara.Application.CostEstimation.Services;
using Voyara.Application.DTOs;
using Voyara.Domain.Entities.CostEstimation;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.CostEstimation;

public sealed class CostEstimationHandlersTests
{
    [Fact]
    public async Task GenerateCostEstimate_ShouldReturnNotFound_WhenJourneyMissing()
    {
        var handler = new GenerateCostEstimateCommandHandler(
            new FakeJourneyRepository(),
            new FakeTransportEstimator(),
            new FakeAccommodationEstimator(),
            new FakeActivitiesEstimator(),
            new FakeCurrentUser(Guid.NewGuid()),
            new FakeUnitOfWork());

        var result = await handler.Handle(new GenerateCostEstimateCommand(Guid.NewGuid(), "USD"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task GenerateCostEstimate_ShouldRecordSnapshotAndSave_WhenValid()
    {
        var journey = Journey.Create("Cairo Trip", 2, false, Guid.NewGuid());
        var uow = new FakeUnitOfWork();
        var handler = new GenerateCostEstimateCommandHandler(
            new FakeJourneyRepository(journey),
            new FakeTransportEstimator(),
            new FakeAccommodationEstimator(),
            new FakeActivitiesEstimator(),
            new FakeCurrentUser(Guid.NewGuid()),
            uow);

        var result = await handler.Handle(new GenerateCostEstimateCommand(journey.Id, " "), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("USD", result.Value.Currency);
        Assert.Equal(300m, result.Value.TotalCost);
        Assert.Single(journey.CostSnapshots);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task ConvertCostBreakdown_ShouldRejectBlankTargetCurrency()
    {
        var journey = Journey.Create("Cairo Trip", 2, false, Guid.NewGuid());
        var handler = new ConvertCostBreakdownQueryHandler(
            new FakeJourneyRepository(journey),
            new FakeTransportEstimator(),
            new FakeAccommodationEstimator(),
            new FakeActivitiesEstimator(),
            new FakeExchangeRateProvider(Result.Success(1m)));

        var result = await handler.Handle(new ConvertCostBreakdownQuery(journey.Id, " "), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task ConvertCostBreakdown_ShouldConvertAmounts_WhenRateAvailable()
    {
        var journey = Journey.Create("Cairo Trip", 2, false, Guid.NewGuid());
        var handler = new ConvertCostBreakdownQueryHandler(
            new FakeJourneyRepository(journey),
            new FakeTransportEstimator(),
            new FakeAccommodationEstimator(),
            new FakeActivitiesEstimator(),
            new FakeExchangeRateProvider(Result.Success(0.90m)));

        var result = await handler.Handle(new ConvertCostBreakdownQuery(journey.Id, "eur"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("EUR", result.Value.TargetCurrency);
        Assert.Equal(270m, result.Value.ConvertedTotalCost);
    }

    [Fact]
    public async Task ConvertCostBreakdown_ShouldReturnFailure_WhenFxProviderFails()
    {
        var journey = Journey.Create("Cairo Trip", 2, false, Guid.NewGuid());
        var handler = new ConvertCostBreakdownQueryHandler(
            new FakeJourneyRepository(journey),
            new FakeTransportEstimator(),
            new FakeAccommodationEstimator(),
            new FakeActivitiesEstimator(),
            new FakeExchangeRateProvider(Result.Failure<decimal>(Error.Failure("Fx.Unavailable", "Down"))));

        var result = await handler.Handle(new ConvertCostBreakdownQuery(journey.Id, "EUR"), CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    private sealed class FakeJourneyRepository(params Journey[] journeys) : IJourneyRepository
    {
        public Task<Journey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(journeys.FirstOrDefault(j => j.Id == id));
        public void Add(Journey journey) { }
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<Journey>> GetRecommendedCandidatesAsync(int? totalDays, int take, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Journey>>(Array.Empty<Journey>());
    }

    private sealed class FakeTransportEstimator : ITransportationCostEstimator
    {
        public Task<CategoryCostEstimateResponse> EstimateAsync(Journey journey, string currency = "USD", CancellationToken cancellationToken = default)
            => Task.FromResult(new CategoryCostEstimateResponse("Transportation", 100m, 85m, 125m, currency, [new CostLineResponse("Metro", 100m, currency, "Transportation")]));

        public Task<(IReadOnlyList<CostLine> Lines, CostRange Range)> CalculateDomainLinesAsync(Journey journey, string currency, CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<CostLine>, CostRange)>(([new CostLine(CostCategory.Transportation, "Metro", Money.Create(100m, currency))], CostRange.Create(Money.Create(85m, currency), Money.Create(125m, currency))));
    }

    private sealed class FakeAccommodationEstimator : IAccommodationCostEstimator
    {
        public Task<CategoryCostEstimateResponse> EstimateAsync(Journey journey, string currency = "USD", string? tier = null, CancellationToken cancellationToken = default)
            => Task.FromResult(new CategoryCostEstimateResponse("Accommodation", 100m, 85m, 125m, currency, [new CostLineResponse("Hotel", 100m, currency, "Accommodation")]));

        public Task<(IReadOnlyList<CostLine> Lines, CostRange Range)> CalculateDomainLinesAsync(Journey journey, string currency, string? tier = null, CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<CostLine>, CostRange)>(([new CostLine(CostCategory.Accommodation, "Hotel", Money.Create(100m, currency))], CostRange.Create(Money.Create(85m, currency), Money.Create(125m, currency))));
    }

    private sealed class FakeActivitiesEstimator : IActivitiesCostEstimator
    {
        public Task<CategoryCostEstimateResponse> EstimateAsync(Journey journey, string currency = "USD", CancellationToken cancellationToken = default)
            => Task.FromResult(new CategoryCostEstimateResponse("Activities", 100m, 85m, 125m, currency, [new CostLineResponse("Tickets", 100m, currency, "Activities")]));

        public Task<(IReadOnlyList<CostLine> Lines, CostRange Range)> CalculateDomainLinesAsync(Journey journey, string currency, CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<CostLine>, CostRange)>(([new CostLine(CostCategory.Activities, "Tickets", Money.Create(100m, currency))], CostRange.Create(Money.Create(85m, currency), Money.Create(125m, currency))));
    }

    private sealed class FakeExchangeRateProvider(Result<decimal> result) : IExchangeRateProvider
    {
        public Task<Result<decimal>> GetRateAsync(string baseCurrency, string targetCurrency, CancellationToken cancellationToken = default)
            => Task.FromResult(result);
    }

    private sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string? Email => "test@voyara.test";
        public bool IsAuthenticated => userId.HasValue;
        public bool IsInRole(string role) => false;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { SaveCalls++; return Task.FromResult(1); }
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}

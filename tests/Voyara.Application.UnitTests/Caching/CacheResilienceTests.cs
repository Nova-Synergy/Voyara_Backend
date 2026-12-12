using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Voyara.Infrastructure.Caching;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Caching;

public sealed class CacheResilienceTests
{
    [Fact]
    public void ResultWithValue_RoundTripsThroughSystemTextJson()
    {
        object successPayload = Result.Success("cached-destination");
        var successJson = JsonSerializer.Serialize(successPayload);
        var restoredSuccess = JsonSerializer.Deserialize<Result<string>>(successJson);

        Assert.NotNull(restoredSuccess);
        Assert.True(restoredSuccess!.IsSuccess);
        Assert.Equal("cached-destination", restoredSuccess.Value);

        object failurePayload = Result.Failure<string>(Error.NotFound("Destination.NotFound", "Missing"));
        var failureJson = JsonSerializer.Serialize(failurePayload);
        var restoredFailure = JsonSerializer.Deserialize<Result<string>>(failureJson);

        Assert.NotNull(restoredFailure);
        Assert.True(restoredFailure!.IsFailure);
        Assert.Equal("Destination.NotFound", restoredFailure.Error.Code);
        Assert.Equal(ErrorType.NotFound, restoredFailure.Error.Type);
    }

    [Fact]
    public void NonGenericResult_RoundTripsThroughSystemTextJson()
    {
        var json = JsonSerializer.Serialize(Result.Success());
        var restored = JsonSerializer.Deserialize<Result>(json);

        Assert.NotNull(restored);
        Assert.True(restored!.IsSuccess);
    }

    [Fact]
    public async Task RedisCacheService_FailsOpen_WhenRedisIsUnavailable()
    {
        var options = Options.Create(new RedisOptions { ConnectionString = "127.0.0.1:1,connectTimeout=100" });
        var cache = new RedisCacheService(options, NullLogger<RedisCacheService>.Instance);

        var cached = await cache.GetAsync<Result<string>>("missing-key", TestContext.Current.CancellationToken);
        Assert.Null(cached);

        await cache.SetAsync("key", Result.Success("val"), TimeSpan.FromMinutes(5), ["destinations"], TestContext.Current.CancellationToken);
        await cache.RemoveAsync("key", TestContext.Current.CancellationToken);
        await cache.RemoveByTagAsync("destinations", TestContext.Current.CancellationToken);
    }
}

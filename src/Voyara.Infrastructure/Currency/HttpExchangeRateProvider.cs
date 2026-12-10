using System.Text.Json;
using Microsoft.Extensions.Logging;
using Voyara.Application.Abstractions;
using Voyara.SharedKernel.Results;

namespace Voyara.Infrastructure.Currency;

/// <summary>
/// Live rates from the open access endpoint of ExchangeRate-API (GET v6/latest/{base}). Its terms require
/// an attribution link wherever the rates are shown. Failures are returned as results, never thrown.
/// </summary>
public sealed class HttpExchangeRateProvider : IExchangeRateProvider
{
    /// <summary>Name of the configured <see cref="HttpClient"/>.</summary>
    public const string ClientName = "ExchangeRates";

    private readonly IHttpClientFactory _clientFactory;
    private readonly ILogger<HttpExchangeRateProvider> _logger;

    /// <summary>Creates the provider.</summary>
    public HttpExchangeRateProvider(IHttpClientFactory clientFactory, ILogger<HttpExchangeRateProvider> logger)
    {
        _clientFactory = clientFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<decimal>> GetRateAsync(
        string baseCurrency,
        string targetCurrency,
        CancellationToken cancellationToken = default)
    {
        var source = baseCurrency.Trim().ToUpperInvariant();
        var target = targetCurrency.Trim().ToUpperInvariant();

        try
        {
            using var client = _clientFactory.CreateClient(ClientName);
            using var response = await client.GetAsync(
                $"v6/latest/{Uri.EscapeDataString(source)}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("FX service returned HTTP {Status} for {Base}", (int)response.StatusCode, source);
                return Unavailable(source, target);
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            return TryReadRate(document.RootElement, target, out var rate)
                ? Result.Success(rate)
                : Unavailable(source, target);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException or IOException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogWarning(exception, "FX service call failed for {Base}->{Target}", source, target);
            return Unavailable(source, target);
        }
    }

    private static bool TryReadRate(JsonElement root, string target, out decimal rate)
    {
        rate = 0;

        return root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("result", out var result)
            && result.ValueKind == JsonValueKind.String
            && result.GetString() == "success"
            && root.TryGetProperty("rates", out var rates)
            && rates.ValueKind == JsonValueKind.Object
            && rates.TryGetProperty(target, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetDecimal(out rate)
            && rate > 0;
    }

    private static Result<decimal> Unavailable(string source, string target)
        => Result.Failure<decimal>(Error.Failure(
            "Fx.RateUnavailable", $"No rate available for {source}->{target}."));
}

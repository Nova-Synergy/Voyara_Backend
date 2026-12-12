using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;
using Voyara.Infrastructure.Ai;
using Xunit;

namespace Voyara.Application.UnitTests.AiAssistant;

public sealed class OllamaAiProviderTests
{
    [Fact]
    public async Task GetCompletionAsync_ShouldPropagateCancellation()
    {
        using var client = new HttpClient(new CancelingHandler());
        var provider = new OllamaAiProvider(
            client,
            Options.Create(new AiOptions { OllamaBaseUrl = "http://localhost:11434" }),
            NullLogger<OllamaAiProvider>.Instance);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => provider.GetCompletionAsync("prompt", new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task GetCompletionAsync_ShouldPropagateProviderFailures()
    {
        using var client = new HttpClient(new FailingHandler());
        var provider = new OllamaAiProvider(
            client,
            Options.Create(new AiOptions { OllamaBaseUrl = "http://localhost:11434" }),
            NullLogger<OllamaAiProvider>.Instance);

        await Assert.ThrowsAsync<HttpRequestException>(() => provider.GetCompletionAsync("prompt", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetCompletionAsync_ShouldReturnProviderReportedTokenUsage()
    {
        using var client = new HttpClient(new JsonResponseHandler(
            """{"response":"Hello","prompt_eval_count":5,"eval_count":2,"done":true}"""));
        var provider = new OllamaAiProvider(
            client,
            Options.Create(new AiOptions { OllamaBaseUrl = "http://localhost:11434" }),
            NullLogger<OllamaAiProvider>.Instance);

        var completion = await provider.GetCompletionAsync("prompt", TestContext.Current.CancellationToken);

        Assert.Equal("Hello", completion.Content);
        Assert.Equal(7, completion.TokensUsed);
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => throw new HttpRequestException("Ollama unavailable");
    }

    private sealed class CancelingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => Task.FromCanceled<HttpResponseMessage>(new CancellationToken(canceled: true));
    }

    private sealed class JsonResponseHandler(string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json")
            });
    }
}

using Voyara.Application.AiAssistant.Commands.RequestTravelRecommendations;
using Xunit;

namespace Voyara.Application.UnitTests.AiAssistant;

public sealed class RequestTravelRecommendationsCommandValidatorTests
{
    private readonly RequestTravelRecommendationsCommandValidator _validator = new();

    [Fact]
    public async Task Validate_ShouldRejectPromptLongerThan2000Characters()
    {
        var command = new RequestTravelRecommendationsCommand(Guid.NewGuid(), new string('x', 2001));

        var result = await _validator.ValidateAsync(command, TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(command.Prompt));
    }

    [Fact]
    public async Task Validate_ShouldAcceptNullAndMaximumLengthPrompts()
    {
        var withoutPrompt = await _validator.ValidateAsync(
            new RequestTravelRecommendationsCommand(Guid.NewGuid()),
            TestContext.Current.CancellationToken);
        var maximumPrompt = await _validator.ValidateAsync(
            new RequestTravelRecommendationsCommand(Guid.NewGuid(), new string('x', 2000)),
            TestContext.Current.CancellationToken);

        Assert.True(withoutPrompt.IsValid);
        Assert.True(maximumPrompt.IsValid);
    }
}
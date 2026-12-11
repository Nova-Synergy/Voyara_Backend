using FluentValidation;

namespace Voyara.Application.AiAssistant.Commands.RequestTravelRecommendations;

/// <summary>Validates recommendation prompts before they are added to an AI request.</summary>
public sealed class RequestTravelRecommendationsCommandValidator : AbstractValidator<RequestTravelRecommendationsCommand>
{
    /// <summary>Creates the validator.</summary>
    public RequestTravelRecommendationsCommandValidator()
    {
        RuleFor(command => command.ConversationId).NotEmpty();
        RuleFor(command => command.Prompt)
            .MaximumLength(2000)
            .When(command => command.Prompt is not null);
    }
}
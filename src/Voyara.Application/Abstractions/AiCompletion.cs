namespace Voyara.Application.Abstractions;

/// <summary>AI response and optional provider-reported token usage.</summary>
public sealed record AiCompletion(string Content, int? TokensUsed = null);

namespace Voyara.Api.Contracts.Community;

/// <summary>Request body used when an administrator rejects a review.</summary>
public sealed record RejectReviewRequest(string Reason);

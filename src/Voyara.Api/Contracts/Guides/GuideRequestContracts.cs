
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Voyara.Api.Contracts.Guides;

/// <summary>
/// Body of the create guide request endpoint.
/// The tourist is taken from the access token, never from the body.
/// </summary>
public sealed record CreateGuideRequestRequest(
    [property: JsonRequired] Guid GuideProfileId,
    [property: JsonRequired] DateOnly Date,
    [property: JsonRequired] TimeOnly StartTime,
    [property: JsonRequired] int DurationHours,
    [property: JsonRequired] int PartySize,
    string PreferredLanguage,
    string? SpecialRequirements
);

/// <summary>
/// Body of the accept endpoint: the terms the guide agrees to.
/// </summary>
public sealed record AcceptGuideRequestRequest(
    [property: Required] string MeetingLocation,
    [property: JsonRequired] decimal AgreedPrice,
    [property: Required] string Currency
);

/// <summary>
/// Body of the reject endpoint.
/// </summary>
public sealed record RejectGuideRequestRequest(
    [property: Required] string Reason
);

/// <summary>
/// Body of the send message endpoint.
/// </summary>
public sealed record SendChatMessageRequest(
    [property: Required] string Text
);

/// <summary>
/// Body of the create review endpoint.
/// Rating statistics are computed server-side.
/// </summary>
public sealed record CreateGuideReviewRequest(
    [property: JsonRequired] Guid GuideRequestId,
    [property: JsonRequired] int Rating,
    [property: Required] string Text
);

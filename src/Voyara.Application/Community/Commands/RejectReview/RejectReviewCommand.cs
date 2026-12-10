using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Community.Commands.RejectReview;

/// <summary>Rejects a pending or reported review with a reason (admin only).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record RejectReviewCommand(
    Guid ReviewId,
    string Reason) : ICommand;

using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Community.Commands.ApproveReview;

/// <summary>Approves a pending or reported review (admin only).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record ApproveReviewCommand(Guid ReviewId) : ICommand;

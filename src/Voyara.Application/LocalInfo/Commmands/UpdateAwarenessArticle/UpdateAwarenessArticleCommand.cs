using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.LocalInfo.Commands.UpdateAwarenessArticle;

[AuthorizeRequest(Roles.Admin)]
public sealed record UpdateAwarenessArticleCommand(
    Guid Id,
    string Title,
    string Body,
    string Topic,
    string Source) : ICommand;
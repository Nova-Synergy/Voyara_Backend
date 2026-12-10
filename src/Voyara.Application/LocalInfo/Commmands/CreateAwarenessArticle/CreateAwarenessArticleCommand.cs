using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.LocalInfo.Commands.CreateAwarenessArticle;

[AuthorizeRequest(Roles.Admin)]
public sealed record CreateAwarenessArticleCommand(
    string Title,
    string Body,
    string Topic,
    string Source) : ICommand<Guid>;
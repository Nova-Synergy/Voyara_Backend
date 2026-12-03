using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.LocalInfo.Commands.DeleteAwarenessArticle;

[AuthorizeRequest(Roles.Admin)]
public sealed record DeleteAwarenessArticleCommand(Guid Id) : ICommand;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.LocalInfo.Queries.GetAwarenessArticleById;

public sealed record GetAwarenessArticleByIdQuery(Guid Id)
    : IQuery<AwarenessArticleResponse>;
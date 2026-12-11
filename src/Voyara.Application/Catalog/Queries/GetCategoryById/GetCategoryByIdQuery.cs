using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Catalog.Queries.GetCategoryById;

public sealed record GetCategoryByIdQuery(Guid Id)
    : IQuery<CategoryResponse>;
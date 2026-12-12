using MediatR;
using Voyara.Application.Community.DTOs;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.Community;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Queries.GetPlaceSuggestions;

public sealed class GetPlaceSuggestionsQueryHandler
    : IRequestHandler<GetPlaceSuggestionsQuery, Result<PagedResult<PlaceSuggestionResponse>>>
{
    private readonly IPlaceSuggestionRepository _repository;

    public GetPlaceSuggestionsQueryHandler(IPlaceSuggestionRepository repository)
        => _repository = repository;

    public async Task<Result<PagedResult<PlaceSuggestionResponse>>> Handle(
        GetPlaceSuggestionsQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var skip = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        var suggestions = await _repository.SearchAsync(request.Status, request.Search, skip, pageSize, cancellationToken);
        var totalCount = await _repository.CountAsync(request.Status, request.Search, cancellationToken);
        var items = suggestions.Select(PlaceSuggestionResponse.From).ToList();
        return Result.Success(new PagedResult<PlaceSuggestionResponse>(items, totalCount, page, pageSize));
    }
}

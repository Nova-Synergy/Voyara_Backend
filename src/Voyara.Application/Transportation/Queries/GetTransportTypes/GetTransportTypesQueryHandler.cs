using MediatR;
using Voyara.Application.DTOs.Transportation;
using Voyara.Domain.Repositories.Transportation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Transportation.Queries.GetTransportTypes;

/// <summary>Reads transport type reference data.</summary>
public sealed class GetTransportTypesQueryHandler : IRequestHandler<GetTransportTypesQuery, Result<IReadOnlyList<TransportTypeReferenceResponse>>>
{
    private readonly ITransportTypeRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetTransportTypesQueryHandler(ITransportTypeRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TransportTypeReferenceResponse>>> Handle(GetTransportTypesQuery request, CancellationToken cancellationToken)
    {
        var types = await _repository.ListAsync(cancellationToken);
        return types.Select(t => new TransportTypeReferenceResponse(t.Id, t.Code, t.Name)).ToList();
    }
}

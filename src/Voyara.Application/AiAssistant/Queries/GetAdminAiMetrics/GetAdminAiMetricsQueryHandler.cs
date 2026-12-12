using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.AiAssistant.Queries.GetAdminAiMetrics;

/// <summary>Reads persisted aggregates for the admin AI monitoring dashboard.</summary>
public sealed class GetAdminAiMetricsQueryHandler : IRequestHandler<GetAdminAiMetricsQuery, Result<AiMonitoringMetricsResponse>>
{
    private readonly IAdminAiMonitoringRepository _repository;

    /// <summary>Creates the handler.</summary>
    public GetAdminAiMetricsQueryHandler(IAdminAiMonitoringRepository repository) => _repository = repository;

    /// <inheritdoc />
    public async Task<Result<AiMonitoringMetricsResponse>> Handle(GetAdminAiMetricsQuery request, CancellationToken cancellationToken)
        => await _repository.GetMetricsAsync(cancellationToken);
}

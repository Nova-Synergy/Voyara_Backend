using Voyara.Application.DTOs;

namespace Voyara.Application.Abstractions;

/// <summary>Read-only operational metrics for administrator AI monitoring.</summary>
public interface IAdminAiMonitoringRepository
{
    /// <summary>Gets aggregates from persisted conversations and messages without exposing their content.</summary>
    Task<AiMonitoringMetricsResponse> GetMetricsAsync(CancellationToken cancellationToken = default);
}

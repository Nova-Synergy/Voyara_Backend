using MediatR;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.AiAssistant.Queries.GetAdminAiMetrics;

/// <summary>Requests operational AI conversation metrics for administrators.</summary>
public sealed record GetAdminAiMetricsQuery : IRequest<Result<AiMonitoringMetricsResponse>>;

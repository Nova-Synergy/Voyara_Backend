using MediatR;
using Voyara.Application.DTOs;
using Voyara.Application.Moderation.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Moderation.Queries.GetReports;

/// <summary>Handles <see cref="GetReportsQuery"/>.</summary>
public sealed class GetReportsQueryHandler
    : IRequestHandler<GetReportsQuery, Result<PagedResult<ReportResponse>>>
{
    private readonly IReportReadRepository _reports;

    /// <summary>Creates the handler.</summary>
    public GetReportsQueryHandler(IReportReadRepository reports) => _reports = reports;

    /// <inheritdoc />
    public async Task<Result<PagedResult<ReportResponse>>> Handle(
        GetReportsQuery request,
        CancellationToken cancellationToken)
    {
        var criteria = new ReportSearchCriteria(
            request.Status,
            request.TargetType,
            request.TargetId,
            request.ReporterId,
            string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            request.ActionTaken,
            request.ResolvedBy,
            request.CreatedFrom,
            request.CreatedTo,
            request.OldestFirst);

        return await _reports.SearchAsync(
            criteria,
            Math.Max(1, request.Page),
            Math.Clamp(request.PageSize, 1, 100),
            cancellationToken);
    }
}

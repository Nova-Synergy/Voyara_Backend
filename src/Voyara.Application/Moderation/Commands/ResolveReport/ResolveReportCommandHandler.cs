using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Repositories.Moderation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Moderation.Commands.ResolveReport;

/// <summary>
/// Handles taking a moderation action on a report that is under investigation: the action is applied to the
/// reported item and recorded on the report, both in the same unit of work.
/// </summary>
public sealed class ResolveReportCommandHandler
    : IRequestHandler<ResolveReportCommand, Result>
{
    private readonly IReportRepository _reportRepository;
    private readonly IReportTargetGateway _targets;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="ResolveReportCommandHandler"/> class.
    /// </summary>
    /// <param name="reportRepository">The repository used to retrieve reports.</param>
    /// <param name="targets">Applies the moderation action to the reported item.</param>
    /// <param name="unitOfWork">The unit of work used to save changes.</param>
    /// <param name="currentUser">The service providing the current user's identity.</param>
    public ResolveReportCommandHandler(
        IReportRepository reportRepository,
        IReportTargetGateway targets,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _reportRepository = reportRepository;
        _targets = targets;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Moves the report to <c>ActionTaken</c> and applies the action to the reported item.
    /// The report transition is checked first, so an action is never applied for a report that is not
    /// under investigation. When the action cannot be applied nothing is saved.
    /// </summary>
    /// <param name="request">The command containing the report identifier and action.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A successful result, or the reason the action could not be taken.</returns>
    public async Task<Result> Handle(
        ResolveReportCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid adminId)
        {
            return Result.Failure(
                Error.Unauthorized(
                    "Report.Unauthenticated",
                    "Authentication is required to resolve a report."));
        }

        var report = await _reportRepository.GetByIdAsync(
            request.ReportId,
            cancellationToken);

        if (report is null)
        {
            return Result.Failure(
                Error.NotFound(
                    "Report.NotFound",
                    $"Report '{request.ReportId}' was not found."));
        }

        var result = report.Resolve(adminId, request.Action);

        if (result.IsFailure)
        {
            return Result.Failure(result.Error);
        }

        var applied = await _targets.ApplyActionAsync(
            report.TargetType,
            report.TargetId,
            request.Action,
            adminId,
            cancellationToken);

        if (applied.IsFailure)
        {
            return applied;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

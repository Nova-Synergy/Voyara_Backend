using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Moderation;
using Voyara.Domain.Repositories.Moderation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Moderation.Commands.SubmitReport;

/// <summary>
/// Handles submitting a moderation report on behalf of the currently authenticated user.
/// The report is validated by the <see cref="Report"/> aggregate, the reported item must exist and must
/// not belong to the reporter, and the same user cannot report the same item twice.
/// </summary>
public sealed class SubmitReportCommandHandler
    : IRequestHandler<SubmitReportCommand, Result<Guid>>
{
    private readonly IReportRepository _repository;
    private readonly IReportTargetGateway _targets;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="SubmitReportCommandHandler"/> class.
    /// </summary>
    /// <param name="repository">The repository used to check existing reports and persist new report aggregates.</param>
    /// <param name="targets">Used to confirm that the reported item exists and who owns it.</param>
    /// <param name="unitOfWork">The unit of work used to commit changes to the database.</param>
    /// <param name="currentUser">The service providing information about the currently authenticated user.</param>
    public SubmitReportCommandHandler(
        IReportRepository repository,
        IReportTargetGateway targets,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _targets = targets;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Processes the <see cref="SubmitReportCommand"/>: verifies authentication, builds the
    /// <see cref="Report"/> aggregate, checks the target, prevents duplicate reports and persists the report.
    /// </summary>
    /// <param name="request">The command containing the report target details, reason, and optional comment.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A <see cref="Result{TValue}"/> containing the identifier of the newly created <see cref="Report"/> on success;
    /// otherwise a failure: unauthenticated, domain validation, target not found, own content, or already reported.
    /// </returns>
    public async Task<Result<Guid>> Handle(
        SubmitReportCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid reporterId)
        {
            return Result.Failure<Guid>(
                Error.Unauthorized(
                    "Report.Unauthenticated",
                    "Authentication is required to submit a report."));
        }

        var reportResult = Report.Create(
            reporterId,
            request.TargetType,
            request.TargetId,
            request.Reason,
            request.Comment);

        if (reportResult.IsFailure)
        {
            return Result.Failure<Guid>(reportResult.Error);
        }

        var target = await _targets.FindAsync(
            request.TargetType,
            request.TargetId,
            cancellationToken);

        if (target is null)
        {
            return Result.Failure<Guid>(
                ModerationErrors.TargetNotFound(request.TargetType, request.TargetId));
        }

        if (target.OwnerId == reporterId)
        {
            return Result.Failure<Guid>(ModerationErrors.CannotReportOwnContent);
        }

        var alreadyReported =
            await _repository.ExistsByReporterAndTargetAsync(
                reporterId,
                request.TargetType,
                request.TargetId,
                cancellationToken);

        if (alreadyReported)
        {
            return Result.Failure<Guid>(ReportErrors.AlreadyReported);
        }

        var report = reportResult.Value;

        _repository.Add(report);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(report.Id);
    }
}

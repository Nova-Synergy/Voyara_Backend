using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.Administration.Queries.GetCommunityStatistics;
using Voyara.Application.Administration.Queries.GetDashboardStatistics;
using Voyara.Application.Administration.Queries.GetDestinationStatistics;
using Voyara.Application.Administration.Queries.GetReportStatistics;
using Voyara.Application.Administration.Queries.GetTripStatistics;
using Voyara.Application.Administration.Queries.GetUserStatistics;

namespace Voyara.Api.Controllers.Adminstration
{
    /// <summary>Administrator-only statistics for the admin dashboard.</summary>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [Route("api/v1/admin/dashboard/statistics")]
    public sealed class AdminDashboardController : BaseApiController
    {
        /// <summary>Consolidated statistics of the whole platform.</summary>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetDashboardStatisticsQuery(), cancellationToken));

        /// <summary>User statistics.</summary>
        [HttpGet("users")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetUserStatisticsQuery(), cancellationToken));

        /// <summary>Destination statistics.</summary>
        [HttpGet("destinations")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetDestinations(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetDestinationStatisticsQuery(), cancellationToken));

        /// <summary>Trip statistics.</summary>
        [HttpGet("trips")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetTrips(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetTripStatisticsQuery(), cancellationToken));

        /// <summary>Community statistics (reviews and place suggestions).</summary>
        [HttpGet("community")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetCommunity(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetCommunityStatisticsQuery(), cancellationToken));

        /// <summary>Moderation report statistics.</summary>
        [HttpGet("reports")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetReports(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetReportStatisticsQuery(), cancellationToken));
    }

}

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
/// <remarks>HTTP GET /api/v1/admin/dashboard/statistics. Requires authentication and administrator authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the dashboard statistics representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the dashboard statistics representation.</response>/// <response code="200">The request succeeded and returned the dashboard statistics data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Statistics.DashboardStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetDashboardStatisticsQuery(), cancellationToken));

        /// <summary>User statistics.</summary>
/// <remarks>HTTP GET /api/v1/admin/dashboard/statistics/users. Requires authentication and administrator authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the user statistics representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the user statistics representation.</response>/// <response code="200">The request succeeded and returned the user statistics data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("users")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Statistics.UserStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetUserStatisticsQuery(), cancellationToken));

        /// <summary>Destination statistics.</summary>
/// <remarks>HTTP GET /api/v1/admin/dashboard/statistics/destinations. Requires authentication and administrator authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the destination statistics representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the destination statistics representation.</response>/// <response code="200">The request succeeded and returned the destination statistics data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("destinations")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Statistics.DestinationStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetDestinations(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetDestinationStatisticsQuery(), cancellationToken));

        /// <summary>Trip statistics.</summary>
/// <remarks>HTTP GET /api/v1/admin/dashboard/statistics/trips. Requires authentication and administrator authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the trip statistics representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the trip statistics representation.</response>/// <response code="200">The request succeeded and returned the trip statistics data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("trips")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Statistics.TripStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetTrips(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetTripStatisticsQuery(), cancellationToken));

        /// <summary>Community statistics (reviews and place suggestions).</summary>
/// <remarks>HTTP GET /api/v1/admin/dashboard/statistics/community. Requires authentication and administrator authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the community statistics representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the community statistics representation.</response>/// <response code="200">The request succeeded and returned the community statistics data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("community")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Statistics.CommunityStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetCommunity(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetCommunityStatisticsQuery(), cancellationToken));

        /// <summary>Moderation report statistics.</summary>
/// <remarks>HTTP GET /api/v1/admin/dashboard/statistics/reports. Requires authentication and administrator authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the report statistics representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the report statistics representation.</response>/// <response code="200">The request succeeded and returned the report statistics data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("reports")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Statistics.ReportStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetReports(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetReportStatisticsQuery(), cancellationToken));
    }

}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Guide;
using Voyara.Application.Guides.Commands.CreateGuideProfile;
using Voyara.Application.Guides.Commands.SubmitGuideApplication;
using Voyara.Application.Guides.Commands.UpdateGuideProfile;
using Voyara.Application.Guides.Queries.GetGuideReviews;
using Voyara.Application.Guides.Queries.GetApprovedGuides;
using Voyara.Application.Guides.Queries.GetGuideProfileDetails;
using Voyara.Application.Guides.Queries.GetMyGuideProfile;
using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Api.Controllers.Guides
{
    /// <summary>Guide directory, own-profile management and verification documents (F-18).</summary>
    [ApiController]
    [Route("api/v1/guides")]
    public sealed class GuidesController : BaseApiController
    {
        /// <summary>Public directory of approved guides with filters and paging.</summary>
/// <remarks>HTTP GET /api/v1/guides. No authentication is required.</remarks>
/// <param name="cityId">Identifier of the city used to filter or associate the record.</param>
/// <param name="language">Language code used to select localized content.</param>
/// <param name="expertiseCategoryId">Identifier of the expertise category associated with this operation.</param>
/// <param name="minRating">Optional min rating value used to filter or select the requested data.</param>
/// <param name="minPrice">Optional min price value used to filter or select the requested data.</param>
/// <param name="maxPrice">Optional max price value used to filter or select the requested data.</param>
/// <param name="pricingUnit">Optional pricing unit value used to filter or select the requested data.</param>
/// <param name="currency">ISO 4217 currency code for the amount or result.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="minReviewCount">Optional lowest number of reviews a guide must have.</param>
/// <param name="sortBy">Optional ordering; highest rating first when omitted.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of guide list item records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of guide list item records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;guide list item dto&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet]
        [AllowAnonymous]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.Guide.GuideListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetApproved(
            [FromQuery] Guid? cityId,
            [FromQuery] string? language,
            [FromQuery] int? expertiseCategoryId,
            [FromQuery] decimal? minRating,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] PricingUnit? pricingUnit,
            [FromQuery] string? currency,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] int? minReviewCount = null,
            [FromQuery] GuideSortBy? sortBy = null,
            CancellationToken cancellationToken = default)
            => HandleResult(await Sender.Send(
                new GetApprovedGuidesQuery(
                    cityId, language, expertiseCategoryId, minRating, minPrice, maxPrice,
                    pricingUnit, currency, page, pageSize, minReviewCount, sortBy),
                cancellationToken));

        /// <summary>Guide profile details. Non-approved profiles are visible only to the owner and admins.</summary>
/// <remarks>HTTP GET /api/v1/guides/{id:guid}. No authentication is required.</remarks>
/// <param name="id">Identifier of the guide addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the guide profile details representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the guide profile details representation.</response>/// <response code="200">The request succeeded and returned the guide profile details data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("{id:guid}")]
        [AllowAnonymous]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guide.GuideProfileDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetGuideProfileDetailsQuery(id), cancellationToken));

        /// <summary>Reviews of a guide, newest first, with paging.</summary>
/// <remarks>HTTP GET /api/v1/guides/{id:guid}/reviews. No authentication is required.</remarks>
/// <param name="id">Identifier of the review addressed by this operation.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of guide review records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of guide review records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;guide review dto&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("{id:guid}/reviews")]
        [AllowAnonymous]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.Guides.GuideReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetReviews(
            Guid id,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
            => HandleResult(await Sender.Send(new GetGuideReviewsQuery(id, page, pageSize), cancellationToken));

        /// <summary>The authenticated user's own profile, in any status.</summary>
/// <remarks>HTTP GET /api/v1/guides/me. Requires authentication.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the guide profile details representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the guide profile details representation.</response>/// <response code="200">The request succeeded and returned the guide profile details data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("me")]
        [Authorize]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guide.GuideProfileDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetMyGuideProfileQuery(), cancellationToken));

        /// <summary>Creates the authenticated user's guide profile (status Pending).</summary>
/// <remarks>HTTP POST /api/v1/guides/profile. Requires authentication.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>201 Created</c> with the new resource identifier on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="201">The resource was created and the new resource identifier is returned.</response>/// <response code="201">The resource was created and its identifier is returned.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPost("profile")]
        [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Create([FromBody] CreateGuideProfileRequest request, CancellationToken cancellationToken)
        {
            var result = await Sender.Send(
                new CreateGuideProfileCommand(
                    request.CityId, request.Bio, request.PhotoUrl, request.YearsOfExperience,
                    request.Languages, request.ExpertiseCategoryIds, request.Availability, request.Pricing),
                cancellationToken);

            return result.IsSuccess
                ? CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value })
                : HandleResult(result);
        }

        /// <summary>Updates the authenticated user's own profile.</summary>
/// <remarks>HTTP PUT /api/v1/guides/profile. Requires authentication.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the new resource identifier.</response>/// <response code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPut("profile")]
        [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Update(
            [FromBody] UpdateGuideProfileRequest request,
            CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(
                new UpdateGuideProfileCommand(
                    request.Bio, request.PhotoUrl, request.YearsOfExperience,
                    request.Languages, request.ExpertiseCategoryIds, request.Availability, request.Pricing),
                cancellationToken));

        /// <summary>Checks that the pending application is complete and ready for admin review.</summary>
/// <remarks>HTTP POST /api/v1/guides/profile/submit. Requires authentication.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the new resource identifier.</response>/// <response code="200">The request succeeded and returned the data data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPost("profile/submit")]
        [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Submit(CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new SubmitGuideApplicationCommand(), cancellationToken));
    }
}

using Microsoft.AspNetCore.Mvc;
using SupportRequests.Api.Contracts;
using SupportRequests.Api.Services;

namespace SupportRequests.Api.Controllers;

[ApiController]
[Route("api/support-requests")]
public sealed class SupportRequestsController(ISupportRequestService supportRequests) : ControllerBase
{
    /// <summary>Filtered, paged search ordered by submittedAt desc, id asc.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<SupportRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<SupportRequestDto>>> Search(
        [FromQuery] SupportRequestSearchQuery query, CancellationToken ct) =>
        await supportRequests.SearchAsync(query.ToFilters(), query.Page, query.PageSize, ct);
}

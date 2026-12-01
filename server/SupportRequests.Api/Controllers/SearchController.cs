using Microsoft.AspNetCore.Mvc;
using SupportRequests.Api.Contracts;
using SupportRequests.Api.Services;

namespace SupportRequests.Api.Controllers;

[ApiController]
[Route("api/search")]
public sealed class SearchController(INaturalSearchService naturalSearch) : ControllerBase
{
    /// <summary>Parses a free-text question into filters and returns page 1 of the matching requests.</summary>
    [HttpPost("natural")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(NaturalSearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<NaturalSearchResponse>> Natural(
        [FromBody] NaturalSearchRequest request, CancellationToken ct) =>
        await naturalSearch.SearchAsync(request, ct);
}

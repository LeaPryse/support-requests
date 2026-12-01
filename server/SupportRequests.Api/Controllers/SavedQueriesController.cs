using Microsoft.AspNetCore.Mvc;
using SupportRequests.Api.Contracts;
using SupportRequests.Api.Services;

namespace SupportRequests.Api.Controllers;

[ApiController]
[Route("api/saved-queries")]
public sealed class SavedQueriesController(ISavedQueryService savedQueries) : ControllerBase
{
    /// <summary>All saved queries, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SavedQueryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SavedQueryDto>>> List(CancellationToken ct) =>
        Ok(await savedQueries.ListAsync(ct));

    /// <summary>Saves the given filters (and optional original question) under a unique name.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(SavedQueryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<SavedQueryDto>> Create(
        [FromBody] CreateSavedQueryRequest request, CancellationToken ct)
    {
        var created = await savedQueries.CreateAsync(request, ct);
        // No GET-by-id endpoint in the contract; Location still points at the resource URI.
        return Created($"/api/saved-queries/{created.Id}", created);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await savedQueries.DeleteAsync(id, ct);
        return NoContent();
    }
}

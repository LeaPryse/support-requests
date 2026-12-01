using Microsoft.AspNetCore.Mvc;
using SupportRequests.Api.Contracts;
using SupportRequests.Api.Services;

namespace SupportRequests.Api.Controllers;

[ApiController]
[Route("api/lookups")]
public sealed class LookupsController(ILookupService lookups) : ControllerBase
{
    /// <summary>Enum options with Hebrew labels (declaration order) and the supported years.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(LookupsDto), StatusCodes.Status200OK)]
    public ActionResult<LookupsDto> Get() => lookups.GetLookups();
}

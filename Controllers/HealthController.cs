using Microsoft.AspNetCore.Mvc;
using proto_back.DTOs.Responses;
using proto_back.Shared;

namespace proto_back.Controllers;

/// <summary>
/// Liveness check and deployed version, for health checks and deployments.
/// </summary>
[ApiController]
[Route("health")]
[Produces("application/json")]
public class HealthController : ControllerBase
{
    /// <summary>
    /// Check that the API answers, and read the deployed version.
    /// </summary>
    /// <remarks>
    /// Public: no <c>access-token</c> header is required. Only tells that the API process
    /// answers: MongoDB and GraphHopper are not checked. <c>version</c> is the tag of the
    /// image (<c>vX.Y.Z</c>), so a deployment can check that the version in
    /// <c>environments/*.yml</c> is the one answering; <c>dev</c> for a local build.
    /// </remarks>
    /// <response code="200">The API answers.</response>
    [HttpGet(Name = "getHealth")]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    public ActionResult<HealthResponse> GetHealth()
    {
        return Ok(new HealthResponse { Status = "ok", Version = AppVersion.Current });
    }
}

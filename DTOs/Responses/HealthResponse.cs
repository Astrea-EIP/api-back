namespace proto_back.DTOs.Responses;

/// <summary>
/// Response body for <c>GET /health</c>.
/// </summary>
public class HealthResponse
{
    /// <summary>Always <c>ok</c> when the API answers.</summary>
    public string Status { get; set; } = null!;

    /// <summary>Version of the running build: the image tag (<c>vX.Y.Z</c>), or <c>dev</c> for a local build.</summary>
    public string Version { get; set; } = null!;
}

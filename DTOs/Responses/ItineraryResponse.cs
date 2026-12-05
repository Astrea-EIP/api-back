using System.Text.Json.Serialization;

namespace proto_back.DTOs.Responses;

/// <summary>
/// Response body for <c>POST /v0/itinerary</c>.
/// </summary>
public class ItineraryResponse
{
    /// <summary>
    /// The computed route, as an ordered list of points from start to end.
    /// </summary>
    [JsonPropertyName("points")]
    public List<PointResponse> Points { get; set; } = new();

    /// <summary>
    /// Total length of the route, in metres.
    /// </summary>
    /// <example>1250.4</example>
    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    /// <summary>
    /// Estimated travel time of the route, in seconds (rounded to the nearest second), as
    /// computed by the routing engine for the mobility profile.
    /// </summary>
    /// <example>900</example>
    [JsonPropertyName("duration")]
    public long Duration { get; set; }
}

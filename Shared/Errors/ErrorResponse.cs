namespace proto_back.Shared.Errors;

/// <summary>
/// Error body returned for client errors (400, 401, 404, 409, 422 and 429), with a readable
/// message and a stable code.
/// </summary>
public class ErrorResponse
{
    /// <summary>Human-readable description of what was wrong with the request.</summary>
    public string Error { get; set; } = null!;

    /// <summary>Stable error code, e.g. <c>ADDRESS_NOT_FOUND</c> or <c>NO_ACCESSIBLE_ROUTE</c>. Branch on it rather than on <c>error</c>: codes never change once released.</summary>
    /// <example>NO_ACCESSIBLE_ROUTE</example>
    public string Code { get; set; } = null!;
}

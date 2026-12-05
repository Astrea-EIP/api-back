namespace proto_back.Shared.Errors;

/// <summary>
/// Stable codes returned in the <c>code</c> field of client error bodies. Unlike the
/// <c>error</c> message, a code never changes once released: clients branch on it to show the
/// right screen. Add new codes here and in <c>docs/api.md</c>; never rename or reuse one.
/// </summary>
public static class ErrorCodes
{
    /// <summary>400: the request body or the query parameters are missing or invalid.</summary>
    public const string InvalidBody = "INVALID_BODY";

    /// <summary>400: the start or end address could not be turned into coordinates.</summary>
    public const string AddressNotFound = "ADDRESS_NOT_FOUND";

    /// <summary>400: the routing engine refused the coordinates of the request.</summary>
    public const string InvalidCoordinates = "INVALID_COORDINATES";

    /// <summary>400: the <c>wheelchair_model_id</c> is not in the wheelchair catalogue.</summary>
    public const string UnknownWheelchairModel = "UNKNOWN_WHEELCHAIR_MODEL";

    /// <summary>401: the email address or the password is wrong.</summary>
    public const string InvalidCredentials = "INVALID_CREDENTIALS";

    /// <summary>404: the signed-in user has not saved a mobility profile yet.</summary>
    public const string ProfileNotFound = "PROFILE_NOT_FOUND";

    /// <summary>409: an account already exists with this email address.</summary>
    public const string EmailAlreadyUsed = "EMAIL_ALREADY_USED";

    /// <summary>422: a point is outside the area covered by the map, or too far from any path.</summary>
    public const string OutOfCoverage = "OUT_OF_COVERAGE";

    /// <summary>422: no route matching the mobility profile was found between the two points.</summary>
    public const string NoAccessibleRoute = "NO_ACCESSIBLE_ROUTE";

    /// <summary>429: too many attempts in a short time.</summary>
    public const string TooManyRequests = "TOO_MANY_REQUESTS";
}

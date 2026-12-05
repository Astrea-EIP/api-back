namespace proto_back.Shared.Errors;

/// <summary>
/// The routing engine refused the mobility profile or the points of the request. Returned as a 400.
/// </summary>
public sealed class InvalidEngineInputException : ApiException
{
    public InvalidEngineInputException(string message, Exception? innerException = null)
        : base(StatusCodes.Status400BadRequest, message, innerException)
    {
    }
}

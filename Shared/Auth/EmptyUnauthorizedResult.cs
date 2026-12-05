using Microsoft.AspNetCore.Mvc;

namespace proto_back.Shared.Auth;

/// <summary>
/// A <c>401</c> with an empty body, like the one of <c>AccessTokenMiddleware</c>.
/// <see cref="UnauthorizedResult"/> cannot be used: in an <c>[ApiController]</c>, ASP.NET Core
/// turns it into a <c>ProblemDetails</c> body, which the API contract does not describe.
/// </summary>
public sealed class EmptyUnauthorizedResult : ActionResult
{
    public override void ExecuteResult(ActionContext context)
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }
}

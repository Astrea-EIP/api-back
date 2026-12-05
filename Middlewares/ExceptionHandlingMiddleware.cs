using System.Text.Json;
using proto_back.Interfaces.IRepositories;
using proto_back.Models.Entities;
using proto_back.Shared.Errors;

namespace proto_back.Middlewares;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IServiceScopeFactory scopeFactory)
    {
        _next = next;
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException ex)
        {
            // Client error with a readable message: not a crash, so no error log in MongoDB.
            _logger.LogInformation("Client error {StatusCode}: {Message}", ex.StatusCode, ex.Message);

            context.Response.StatusCode = ex.StatusCode;
            context.Response.ContentType = "application/json";
            if (ex is TooManyRequestsException tooMany)
            {
                context.Response.Headers.RetryAfter = tooMany.RetryAfterSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            var json = JsonSerializer.Serialize(new ErrorResponse { Error = ex.Message, Code = ex.Code }, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(json);
        }
        catch (Exception ex)
        {
            var errorId = Guid.NewGuid().ToString("N");

            _logger.LogError(ex, "Unhandled exception caught. ErrorId: {ErrorId}", errorId);

            // Capture the request data now: the background task below often runs after the
            // response is sent, when the HttpContext has already been released.
            var requestPath = context.Request.Path.Value ?? string.Empty;
            var httpMethod = context.Request.Method;

            // Persist error log to MongoDB asynchronously (fire-and-forget)
            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<IErrorLogRepository>();

                    var errorLog = new ErrorLog
                    {
                        ErrorId = errorId,
                        Message = ex.Message,
                        StackTrace = ex.StackTrace,
                        RequestPath = requestPath,
                        HttpMethod = httpMethod,
                        OccurredAt = DateTime.UtcNow
                    };

                    await repo.CreateAsync(errorLog);
                }
                catch (Exception dbEx)
                {
                    // If MongoDB is down, log but don't lose the original error response
                    _logger.LogError(dbEx, "Failed to persist error log to MongoDB. ErrorId: {ErrorId}", errorId);
                }
            });

            // Return 500 with ServerErrorResponse
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var response = new ServerErrorResponse
            {
                Error = ex.Message,
                ErrorId = errorId
            };

            var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(json);
        }
    }
}

using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Shared.Errors;

namespace BookingSimulator.Api.Interface.Middleware;

/// <summary>
/// Chuyển lỗi thành schema thống nhất `{ error_code, message, request_id, timestamp }`.
/// </summary>
public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (DomainRuleException exception)
        {
            await WriteAsync(
                context,
                MapStatus(exception.ErrorCode),
                exception.ErrorCode,
                exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled exception while processing request");
            await WriteAsync(
                context,
                StatusCodes.Status500InternalServerError,
                ErrorCodes.InternalError,
                "Đã xảy ra lỗi không mong đợi.");
        }
    }

    public static int MapStatus(string errorCode) => errorCode switch
    {
        ErrorCodes.ValidationError => StatusCodes.Status400BadRequest,
        ErrorCodes.SyncPending => StatusCodes.Status409Conflict,
        ErrorCodes.SyncResultConflict => StatusCodes.Status409Conflict,
        ErrorCodes.SyncRequestNotFound => StatusCodes.Status404NotFound,
        ErrorCodes.SyncKeyRejected => StatusCodes.Status401Unauthorized,
        ErrorCodes.SyncNotConfigured => StatusCodes.Status503ServiceUnavailable,
        ErrorCodes.RoomsNotSynced => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static async Task WriteAsync(HttpContext context, int status, string errorCode, string message)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";

        var requestId = context.Items[RequestIdMiddleware.ItemKey] as string ?? context.TraceIdentifier;

        await context.Response.WriteAsJsonAsync(
            ErrorPayload.Create(errorCode, message, requestId));
    }
}

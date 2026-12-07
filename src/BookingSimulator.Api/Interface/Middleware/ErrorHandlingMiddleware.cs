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
        ErrorCodes.GuestIdRequired => StatusCodes.Status400BadRequest,
        ErrorCodes.RoomRateNotConfigured => StatusCodes.Status422UnprocessableEntity,
        ErrorCodes.InvalidDateRange => StatusCodes.Status400BadRequest,
        ErrorCodes.GuestCountExceedsCapacity => StatusCodes.Status400BadRequest,
        ErrorCodes.ResetConfirmationRequired => StatusCodes.Status400BadRequest,
        ErrorCodes.BookingNotFound => StatusCodes.Status404NotFound,
        ErrorCodes.RoomNotFound => StatusCodes.Status404NotFound,
        ErrorCodes.BookingOverlap => StatusCodes.Status409Conflict,
        ErrorCodes.BookingStatusInvalid => StatusCodes.Status409Conflict,
        ErrorCodes.RoomNotReady => StatusCodes.Status409Conflict,
        ErrorCodes.RoomBlocked => StatusCodes.Status409Conflict,
        ErrorCodes.StaleTurnover => StatusCodes.Status409Conflict,
        ErrorCodes.DeliveryStateInvalid => StatusCodes.Status409Conflict,
        ErrorCodes.CheckInDateInvalid => StatusCodes.Status409Conflict,
        ErrorCodes.RoomStateConflict => StatusCodes.Status409Conflict,
        ErrorCodes.HotelOpsOperationUnresolved => StatusCodes.Status409Conflict,
        ErrorCodes.StaleEvent => StatusCodes.Status409Conflict,
        ErrorCodes.ResetNotAllowed => StatusCodes.Status409Conflict,
        ErrorCodes.ConcurrencyConflict => StatusCodes.Status409Conflict,
        ErrorCodes.ReadyConditionNotMet => StatusCodes.Status422UnprocessableEntity,
        ErrorCodes.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorCodes.HotelOpsUnreachable => StatusCodes.Status502BadGateway,
        ErrorCodes.HotelOpsRejected => StatusCodes.Status502BadGateway,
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

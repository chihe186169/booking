namespace BookingSimulator.Api.Interface.Middleware;

/// <summary>
/// Gán request id cho mỗi request (từ header hoặc sinh mới) và trả lại trong response header.
/// Error response dùng cùng giá trị trong trường `request_id`.
/// </summary>
public sealed class RequestIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Request-Id";
    public const string ItemKey = "request_id";

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.Request.Headers[HeaderName].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(requestId))
        {
            requestId = Guid.NewGuid().ToString("D");
        }

        context.Items[ItemKey] = requestId;
        context.Response.Headers[HeaderName] = requestId;

        await next(context);
    }
}

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BookingSimulator.Api.Interface.Middleware;
using BookingSimulator.Api.Shared.Errors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BookingSimulator.Api.Interface.Filters;

/// <summary>
/// Bảo vệ endpoint inbound bằng `X-Api-Key`. Khóa lấy từ cấu hình/môi trường, không lưu DB.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ApiKeyAuthenticationAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";
    public const string ConfigKey = "Integration:InboundApiKey";
    public const string EnvironmentVariableName = "BOOKING_SIMULATOR_INBOUND_API_KEY";

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();

        var expected = configuration[ConfigKey];
        if (string.IsNullOrWhiteSpace(expected))
        {
            expected = Environment.GetEnvironmentVariable(EnvironmentVariableName);
        }

        var provided = context.HttpContext.Request.Headers[HeaderName].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(expected)
            && !string.IsNullOrEmpty(provided)
            && Matches(provided, expected))
        {
            return Task.CompletedTask;
        }

        var requestId = context.HttpContext.Items[RequestIdMiddleware.ItemKey] as string
            ?? context.HttpContext.TraceIdentifier;

        context.Result = new JsonResult(new
        {
            error_code = ErrorCodes.Unauthorized,
            message = "API key không hợp lệ hoặc chưa được cấu hình.",
            request_id = requestId,
            timestamp = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
        })
        {
            StatusCode = StatusCodes.Status401Unauthorized,
        };

        return Task.CompletedTask;
    }

    private static bool Matches(string provided, string expected)
    {
        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(provided));
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        return CryptographicOperations.FixedTimeEquals(providedHash, expectedHash);
    }
}

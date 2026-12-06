using System.Globalization;
using System.Text.Json.Serialization;

namespace BookingSimulator.Api.Shared.Errors;

/// <summary>Schema lỗi thống nhất ENG-02: `{ error_code, message, request_id, timestamp }`.</summary>
public sealed record ErrorPayload(
    [property: JsonPropertyName("error_code")] string ErrorCode,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("request_id")] string RequestId,
    [property: JsonPropertyName("timestamp")] string Timestamp)
{
    public static ErrorPayload Create(string errorCode, string message, string requestId) => new(
        errorCode,
        message,
        requestId,
        DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
}

using System.Text.Json;
using System.Text.Json.Serialization;

namespace BookingSimulator.Api.Interface.Contracts;

/// <summary>
/// Mốc thời gian được lưu theo UTC nhưng đọc từ database ra không kèm múi giờ; ghi JSON luôn có hậu tố
/// <c>Z</c> để trình duyệt quy đổi đúng sang giờ Việt Nam.
/// </summary>
/// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#NFR-011</remarks>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTime();

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Kind == DateTimeKind.Local
            ? value.ToUniversalTime()
            : DateTime.SpecifyKind(value, DateTimeKind.Utc));
}

using System.Text.Json;
using BookingSimulator.Api.Interface.Contracts;

namespace BookingSimulator.Api.Tests.Contracts;

public sealed class UtcDateTimeJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new UtcDateTimeJsonConverter() } };

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#NFR-011</summary>
    [Theory]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Utc)]
    public void Stored_utc_time_is_written_with_the_utc_suffix(DateTimeKind kind)
    {
        DateTime? value = new DateTime(2026, 12, 7, 8, 30, 0, kind);

        Assert.Equal("\"2026-12-07T08:30:00Z\"", JsonSerializer.Serialize(value, Options));
    }
}

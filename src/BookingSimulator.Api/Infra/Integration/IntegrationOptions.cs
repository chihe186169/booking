namespace BookingSimulator.Api.Infra.Integration;

/// <summary>Cấu hình tích hợp, bind từ section `Integration`. Khóa không bao giờ ghi vào database.</summary>
public sealed class IntegrationOptions
{
    public const string SectionName = "Integration";

    public const string InboundApiKeyEnvironmentVariable = "BOOKING_SIMULATOR_INBOUND_API_KEY";

    public string InboundApiKey { get; set; } = string.Empty;
}

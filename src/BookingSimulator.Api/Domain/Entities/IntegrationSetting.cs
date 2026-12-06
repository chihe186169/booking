using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.Domain.Entities;

/// <summary>
/// Cấu hình tích hợp một dòng duy nhất. ApiKeyRef là tên biến môi trường, không phải khóa thật.
/// </summary>
public sealed class IntegrationSetting
{
    public int IntegrationSettingId { get; private set; }

    public IntegrationMode Mode { get; private set; }

    public string HotelOpsBaseUrl { get; private set; } = string.Empty;

    public string ApiKeyRef { get; private set; } = string.Empty;

    public DateTime UpdatedAt { get; private set; }

    private IntegrationSetting()
    {
    }

    public static IntegrationSetting Create(
        IntegrationMode mode,
        string hotelOpsBaseUrl,
        string apiKeyRef,
        DateTime now)
    {
        return new IntegrationSetting
        {
            Mode = mode,
            HotelOpsBaseUrl = hotelOpsBaseUrl,
            ApiKeyRef = apiKeyRef,
            UpdatedAt = now,
        };
    }

    public void Update(IntegrationMode mode, string hotelOpsBaseUrl, string apiKeyRef, DateTime now)
    {
        Mode = mode;
        HotelOpsBaseUrl = hotelOpsBaseUrl;
        ApiKeyRef = apiKeyRef;
        UpdatedAt = now;
    }
}

using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Simulation;

/// <summary>Đọc/đổi chế độ tích hợp. API key không lưu ở đây; chỉ giữ tên biến cấu hình.</summary>
public sealed class SimulationModeService(
    IIntegrationSettingRepository integrationSettingRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-069</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-071</summary>
    public async Task<IntegrationSetting> GetAsync(CancellationToken cancellationToken = default) =>
        await integrationSettingRepository.GetAsync(cancellationToken)
        ?? throw new DomainRuleException(
            ErrorCodes.InternalError,
            "Chưa có cấu hình tích hợp. Khởi động lại API để nạp dữ liệu mẫu.");

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-063</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-069</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-071</summary>
    public async Task<IntegrationSetting> UpdateAsync(
        IntegrationMode mode,
        string hotelOpsBaseUrl,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(hotelOpsBaseUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "Địa chỉ HotelOps phải là URL http hoặc https tuyệt đối.");
        }

        var setting = await GetAsync(cancellationToken);
        setting.Update(mode, hotelOpsBaseUrl.TrimEnd('/'), setting.ApiKeyRef, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return setting;
    }
}

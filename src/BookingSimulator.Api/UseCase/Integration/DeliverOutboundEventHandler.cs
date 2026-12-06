using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

/// <summary>Trạng thái giao nhận sau một lần xử lý outbound.</summary>
public sealed record DeliveryOutcome(DeliveryStatus Status, string? Error);

/// <summary>
/// Gửi một sự kiện outbound sang HotelOps sau khi nghiệp vụ cục bộ đã commit. Standalone không gọi ra;
/// lỗi chỉ được ghi `FAILED` kèm nội dung, không bao giờ báo thành công giả và không rollback nghiệp vụ.
/// </summary>
public sealed class DeliverOutboundEventHandler(
    IBookingEventRepository bookingEventRepository,
    IIntegrationSettingRepository integrationSettingRepository,
    IHotelOpsClient hotelOpsClient,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-052</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-064</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-069</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-071</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-072</summary>
    public async Task<DeliveryOutcome> DeliverAsync(
        string eventId,
        CancellationToken cancellationToken = default)
    {
        var outbound = await bookingEventRepository.GetByEventIdAsync(
                eventId, EventDirection.OUTBOUND, cancellationToken)
            ?? throw new DomainRuleException(
                ErrorCodes.ValidationError,
                $"Không tìm thấy bản ghi gửi đi {eventId}.");

        var setting = await integrationSettingRepository.GetAsync(cancellationToken);
        if (setting is null || setting.Mode != IntegrationMode.INTEGRATED)
        {
            // REQ-069: Standalone không gọi ra HotelOps; bản ghi giữ nguyên trạng thái.
            return new DeliveryOutcome(outbound.Status, outbound.LastError);
        }

        var result = await hotelOpsClient.SendBookingEventAsync(
            setting.HotelOpsBaseUrl,
            setting.ApiKeyRef,
            outbound.EventId,
            outbound.Payload,
            cancellationToken);

        outbound.RecordAttempt(result.Acknowledged, result.Error, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new DeliveryOutcome(outbound.Status, outbound.LastError);
    }
}

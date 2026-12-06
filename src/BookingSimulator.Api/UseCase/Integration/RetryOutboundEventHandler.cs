using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

/// <summary>Gửi lại thủ công một bản ghi `FAILED` với cùng `eventId` (cũng là `Idempotency-Key`).</summary>
public sealed class RetryOutboundEventHandler(
    IBookingEventRepository bookingEventRepository,
    IIntegrationSettingRepository integrationSettingRepository,
    DeliverOutboundEventHandler deliverOutboundEventHandler)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-065</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-077</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-078</summary>
    public async Task<DeliveryOutcome> ExecuteAsync(
        string eventId,
        CancellationToken cancellationToken = default)
    {
        var outbound = await bookingEventRepository.GetByEventIdAsync(
                eventId, EventDirection.OUTBOUND, cancellationToken)
            ?? throw new DomainRuleException(
                ErrorCodes.ValidationError,
                $"Không tìm thấy bản ghi gửi đi {eventId}.");

        if (!outbound.CanRetry)
        {
            throw new DomainRuleException(
                ErrorCodes.DeliveryStateInvalid,
                $"Bản ghi {eventId} đang ở trạng thái {outbound.Status}, chỉ gửi lại được bản ghi FAILED.");
        }

        var setting = await integrationSettingRepository.GetAsync(cancellationToken);
        if (setting is null || setting.Mode != IntegrationMode.INTEGRATED)
        {
            // REQ-069: Standalone không gọi ra HotelOps, nên không thể gửi lại.
            throw new DomainRuleException(
                ErrorCodes.DeliveryStateInvalid,
                "Đang ở chế độ STANDALONE: không gửi dữ liệu ra HotelOps. Chuyển sang INTEGRATED để gửi lại.");
        }

        return await deliverOutboundEventHandler.DeliverAsync(eventId, cancellationToken);
    }
}

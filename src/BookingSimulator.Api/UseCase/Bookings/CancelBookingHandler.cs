using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

/// <summary>
/// Hủy reservation: booking `CANCELLED`, giải phóng khoảng ngày; phòng về `READY` chỉ khi đúng booking
/// đang giữ phòng `RESERVED` và phòng không block; không bao giờ chuyển `DIRTY`, không tăng turnover.
/// </summary>
public sealed class CancelBookingHandler(
    IBookingRepository bookingRepository,
    IRoomRepository roomRepository,
    IBookingEventRepository bookingEventRepository,
    OutboundEventFactory outboundEventFactory,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-040</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-041</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-042</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-043</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-092</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-135</summary>
    public Task<BookingActionResult> ExecuteAsync(
        string bookingCode,
        CancellationToken cancellationToken = default)
    {
        return unitOfWork.ExecuteSerializableAsync(async token =>
        {
            var now = clock.UtcNow;
            var (booking, room) = await BookingLookup.GetWithRoomAsync(
                bookingRepository, roomRepository, bookingCode, token);

            if (booking.Status != BookingStatus.RESERVED)
            {
                throw new DomainRuleException(
                    ErrorCodes.BookingStatusInvalid,
                    $"Booking {booking.BookingCode} ở trạng thái {booking.Status}, chỉ hủy được booking RESERVED.");
            }

            booking.Cancel(now);
            room.ReleaseReservation(booking.BookingId, now);

            var outbound = outboundEventFactory.Create(BookingEventType.CANCELLATION, now, booking, room);
            await bookingEventRepository.AddAsync(outbound, token);
            await unitOfWork.SaveChangesAsync(token);

            return BookingActionResult.Applied(booking, room, outbound, now);
        }, cancellationToken);
    }
}

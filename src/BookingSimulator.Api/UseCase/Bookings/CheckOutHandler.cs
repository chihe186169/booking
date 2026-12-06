using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

/// <summary>
/// Trả phòng (kể cả trả sớm, cùng một luồng): booking `CHECKED_OUT`, phòng `DIRTY`, turnover tăng đúng một lần.
/// </summary>
public sealed class CheckOutHandler(
    IBookingRepository bookingRepository,
    IRoomRepository roomRepository,
    IBookingEventRepository bookingEventRepository,
    OutboundEventFactory outboundEventFactory,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-024</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-025</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-026</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-027</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-028</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-029</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-030</summary>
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

            if (booking.Status == BookingStatus.CHECKED_OUT)
            {
                // REQ-029: lặp lại không tạo sự kiện, không tăng turnover.
                return await BookingActionResult.IdempotentAsync(
                    bookingEventRepository, booking, room, BookingEventType.CHECK_OUT, token);
            }

            if (booking.Status != BookingStatus.IN_HOUSE)
            {
                throw new DomainRuleException(
                    ErrorCodes.BookingStatusInvalid,
                    $"Booking {booking.BookingCode} ở trạng thái {booking.Status}, không thể trả phòng.");
            }

            booking.CheckOut(now);
            room.ReleaseDirty(now);

            // REQ-027: payload mang turnoverNo sau khi tăng.
            var outbound = outboundEventFactory.Create(BookingEventType.CHECK_OUT, now, booking, room);
            await bookingEventRepository.AddAsync(outbound, token);
            await unitOfWork.SaveChangesAsync(token);

            return BookingActionResult.Applied(booking, room, outbound, now);
        }, cancellationToken);
    }
}

using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

/// <summary>
/// Nhận phòng: phòng `READY` hoặc `RESERVED` do chính booking giữ, không block, đúng ngày nghiệp vụ,
/// không chồng lấn; gửi lại cho booking `IN_HOUSE` là idempotent. Không có Early Check-in.
/// </summary>
public sealed class CheckInHandler(
    IBookingRepository bookingRepository,
    IRoomRepository roomRepository,
    IBookingEventRepository bookingEventRepository,
    OutboundEventFactory outboundEventFactory,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-015</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-016</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-017</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-018</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-019</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-020</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-090</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-091</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-131</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-132</summary>
    public Task<BookingActionResult> ExecuteAsync(
        string bookingCode,
        CheckInSupplement? supplement = null,
        CancellationToken cancellationToken = default)
    {
        return unitOfWork.ExecuteSerializableAsync(async token =>
        {
            var now = clock.UtcNow;
            var booking = await bookingRepository.GetByCodeAsync(bookingCode.Trim(), token)
                ?? throw new DomainRuleException(
                    ErrorCodes.BookingNotFound,
                    $"Không tìm thấy booking {bookingCode}.");

            var room = await roomRepository.GetByIdAsync(booking.RoomId, token)
                ?? throw new DomainRuleException(
                    ErrorCodes.RoomNotFound,
                    "Không tìm thấy phòng của booking.");

            if (booking.Status == BookingStatus.IN_HOUSE)
            {
                // REQ-020: gửi lặp lại trả kết quả hiện tại, không tạo sự kiện và không đổi mốc nhận phòng.
                return await BookingActionResult.IdempotentAsync(
                    bookingEventRepository, booking, room, BookingEventType.CHECK_IN, token);
            }

            if (booking.Status != BookingStatus.RESERVED)
            {
                throw new DomainRuleException(
                    ErrorCodes.BookingStatusInvalid,
                    $"Booking {booking.BookingCode} ở trạng thái {booking.Status}, không thể nhận phòng.");
            }

            EnsureRoomAcceptsCheckIn(room, booking.BookingId);

            var today = LocalTime.TodayLocal(now);
            if (today < booking.CheckInDate || today >= booking.CheckOutDate)
            {
                throw new DomainRuleException(
                    ErrorCodes.CheckInDateInvalid,
                    $"Booking {booking.BookingCode} chỉ nhận phòng từ {booking.CheckInDate:yyyy-MM-dd} đến trước {booking.CheckOutDate:yyyy-MM-dd}.");
            }

            // REQ-131: giấy tờ rồi điện thoại; giá trị đã có không bị hỏi lại hay ghi đè, lỗi thì không lưu gì.
            var guestId = booking.GuestIdNumber;
            if (guestId is null)
            {
                if (string.IsNullOrWhiteSpace(supplement?.GuestIdNumber))
                {
                    throw new DomainRuleException(
                        ErrorCodes.GuestIdRequired,
                        "Nhận phòng bắt buộc có số CCCD hoặc hộ chiếu.");
                }

                guestId = BookingInputValidator.ValidateGuestId(supplement.GuestIdNumber);
            }

            var guestPhone = booking.GuestPhone ?? BookingInputValidator.ValidatePhone(supplement?.GuestPhone);

            if (await bookingRepository.HasOverlapAsync(
                    room.RoomId, booking.CheckInDate, booking.CheckOutDate, booking.BookingId, token))
            {
                throw new DomainRuleException(
                    ErrorCodes.BookingOverlap,
                    $"Phòng {room.RoomCode} có booking khác chồng lấn khoảng ngày của {booking.BookingCode}.");
            }

            booking.RecordGuestId(guestId);
            booking.RecordGuestPhone(guestPhone);
            booking.CheckIn(now);
            room.Occupy(booking.BookingId, now);

            var outbound = outboundEventFactory.Create(BookingEventType.CHECK_IN, now, booking, room);
            await bookingEventRepository.AddAsync(outbound, token);
            await unitOfWork.SaveChangesAsync(token);

            return new BookingActionResult(
                booking.BookingCode,
                room.RoomCode,
                booking.Status,
                room.Status,
                room.TurnoverNo,
                now,
                false,
                outbound.EventId,
                outbound.Status);
        }, cancellationToken);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-114</summary>
    private static void EnsureRoomAcceptsCheckIn(Room room, int bookingId)
    {
        if (room.IsBlocked)
        {
            throw new DomainRuleException(
                ErrorCodes.RoomBlocked,
                $"Phòng {room.RoomCode} đang bị block.");
        }

        if (room.Status == RoomStatus.MAINTENANCE)
        {
            throw new DomainRuleException(
                ErrorCodes.RoomNotReady,
                $"Phòng {room.RoomCode} đang bảo trì, chưa sẵn sàng đón khách.");
        }

        var readyForThisBooking = (room.Status == RoomStatus.READY && room.CurrentBookingId is null)
            || room.IsHeldBy(bookingId);
        if (!readyForThisBooking)
        {
            throw new DomainRuleException(
                ErrorCodes.RoomNotReady,
                $"Phòng {room.RoomCode} đang ở trạng thái {room.Status}, chưa sẵn sàng đón khách.");
        }
    }
}

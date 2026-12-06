using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

/// <summary>Tra cứu booking và phòng hiện tại của booking, ném lỗi chuẩn khi không tồn tại.</summary>
public static class BookingLookup
{
    public static async Task<(Booking Booking, Room Room)> GetWithRoomAsync(
        IBookingRepository bookingRepository,
        IRoomRepository roomRepository,
        string bookingCode,
        CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByCodeAsync(bookingCode.Trim(), cancellationToken)
            ?? throw new DomainRuleException(
                ErrorCodes.BookingNotFound,
                $"Không tìm thấy booking {bookingCode}.");

        var room = await roomRepository.GetByIdAsync(booking.RoomId, cancellationToken)
            ?? throw new DomainRuleException(
                ErrorCodes.RoomNotFound,
                "Không tìm thấy phòng của booking.");

        return (booking, room);
    }
}

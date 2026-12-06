using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(int bookingId, CancellationToken cancellationToken = default);

    Task<Booking?> GetByCodeAsync(string bookingCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Booking>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Booking>> ListActiveByRoomAsync(int roomId, CancellationToken cancellationToken = default);

    /// <summary>Hai booking chồng lấn khi khoảng ngày giao nhau; trả phòng cùng ngày nhận phòng không tính.</summary>
    Task<bool> HasOverlapAsync(
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        int? excludeBookingId,
        CancellationToken cancellationToken = default);

    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);
}

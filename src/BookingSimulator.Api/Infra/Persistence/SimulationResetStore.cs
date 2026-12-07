using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence;

public sealed class SimulationResetStore(BookingSimulatorDbContext db) : ISimulationResetStore
{
    public async Task<ResetScope> PreviewAsync(CancellationToken cancellationToken = default) => new(
        await LocalBookings().CountAsync(cancellationToken),
        await LocalEvents().CountAsync(cancellationToken),
        await LocalMoves().CountAsync(cancellationToken),
        await db.InboundReceipts.CountAsync(cancellationToken),
        await db.Rooms
            .Where(room => room.HotelOpsRoomId == null && room.LastStatusSource == StatusSource.HOTELOPS)
            .OrderBy(room => room.RoomCode)
            .Select(room => room.RoomCode)
            .ToListAsync(cancellationToken));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-196</summary>
    public async Task<ResetScope> ResetAsync(CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var scope = await PreviewAsync(cancellationToken);
        var rooms = await db.Rooms.Where(room => room.HotelOpsRoomId == null).ToListAsync(cancellationToken);

        var seeds = SeedData.CreateDefaultRooms().ToDictionary(seed => seed.RoomCode);
        foreach (var room in rooms)
        {
            // REQ-085: phòng có trạng thái nhận từ HotelOps giữ nguyên, không tạo READY giả.
            if (room.LastStatusSource != StatusSource.HOTELOPS && seeds.TryGetValue(room.RoomCode, out var seed))
            {
                room.ResetFrom(seed);
            }
            else
            {
                room.DetachBooking();
            }
        }

        db.Rooms.AddRange(seeds.Values.Where(seed => rooms.All(room => room.RoomCode != seed.RoomCode)));

        // Lưu phòng trước để không còn tham chiếu tới booking sắp xóa.
        await db.SaveChangesAsync(cancellationToken);

        await LocalMoves().ExecuteDeleteAsync(cancellationToken);
        await LocalEvents().ExecuteDeleteAsync(cancellationToken);
        await db.InboundReceipts.ExecuteDeleteAsync(cancellationToken);
        await LocalBookings().ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return scope;
    }

    // Booking trên phòng đồng bộ từ HotelOps và lịch sử của chúng nằm ngoài phạm vi reset.
    private IQueryable<Booking> LocalBookings() => db.Bookings.Where(booking =>
        !db.Rooms.Any(room => room.RoomId == booking.RoomId && room.HotelOpsRoomId != null));

    private IQueryable<BookingEvent> LocalEvents() => db.BookingEvents.Where(evt =>
        evt.BookingId == null || LocalBookings().Any(booking => booking.BookingId == evt.BookingId));

    private IQueryable<RoomMoveHistory> LocalMoves() => db.RoomMoveHistories.Where(move =>
        LocalBookings().Any(booking => booking.BookingId == move.BookingId));
}

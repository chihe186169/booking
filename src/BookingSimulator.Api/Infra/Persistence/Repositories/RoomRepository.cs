using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence.Repositories;

public sealed class RoomRepository(BookingSimulatorDbContext db) : IRoomRepository
{
    public Task<Room?> GetByIdAsync(int roomId, CancellationToken cancellationToken = default) =>
        db.Rooms.FirstOrDefaultAsync(room => room.RoomId == roomId, cancellationToken);

    public Task<Room?> GetByCodeAsync(
        string branchCode,
        string roomCode,
        CancellationToken cancellationToken = default) =>
        db.Rooms.FirstOrDefaultAsync(
            room => room.BranchCode == branchCode && room.RoomCode == roomCode,
            cancellationToken);

    public async Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Rooms
            .AsNoTracking()
            .OrderBy(room => room.Floor)
            .ThenBy(room => room.RoomCode)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        db.Rooms.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<Room>> ListMappedForUpdateAsync(
        CancellationToken cancellationToken = default) =>
        await db.Rooms
            .Where(room => room.HotelOpsRoomId != null)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Room room, CancellationToken cancellationToken = default) =>
        await db.Rooms.AddAsync(room, cancellationToken);
}
